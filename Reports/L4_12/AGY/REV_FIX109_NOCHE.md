# REV_FIX109_NOCHE — Revisión cruzada (solo informe)

**Fecha**: 2026-12-23  
**Alcance**: revisión de código en solo lectura (sin ejecutar Unity, sin modificar código/escenas/assets).  
**Entrada revisada**: `Reports/L4_12/AGY/FIX_PASS109_NOCHE.md`  
**Archivos inspeccionados**:
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- `Assets/_Projet/Scripts/Environment/NightVariantController.cs`
- `Assets/_Projet/Scripts/Environment/TimedLightProp.cs` (patrón de suscripción, contexto)
- `Assets/_Projet/Scripts/Urban/StreetLampController.cs` (patrón de suscripción, contexto)
- `Assets/_Projet/Scripts/Urban/WindowLightController.cs` (patrón de suscripción, contexto)
- `Assets/_Projet/Scripts/Urban/StallVisualStateController.cs` (patrón de suscripción, contexto)
- `Assets/_Projet/Scripts/Core/Editor/QaNocheInteriorEditModeTests.cs` (uso de reflexión `OnEnable` citado por el fix)
- `AGENTS.md` (R34)

---

## 1. Resumen ejecutivo

- El cambio reportado **sí existe en el código** y aborda la causa raíz descrita: el emisor ya no aborta el multicast por un suscriptor muerto.
- `DayNightVisualController.NotifyVisualStateChanged` cumple el patrón R34: snapshot de `GetInvocationList()`, salto de targets `UnityEngine.Object` destruidos, `try/catch` por suscriptor.
- `NightVariantController` ahora se desuscribe en `OnDisable` y en `OnDestroy`, y `UpdateVisuals(float)` tiene guardia `if (this == null) return;`.
- **No encontré regresión de “suscriptor desuscrito antes de tiempo” por el par OnEnable/OnDisable**: la reactivación normal vuelve a suscribir y reaplica.
- **Hallazgo real (borde, no introducido por este fix pero queda expuesto por la pregunta de reactivación)**: la caché de deduplicación de `NightVariantController` (`_hasEvaluated/_lastEvaluatedPhase/_lastEvaluatedHour`) no se reinicia al deshabilitar; en un ciclo disable→enable dentro de la misma fase/hora, `UpdateVisuals()` puede retornar temprano y dejar un sprite obsoleto si el renderer fue alterado mientras estaba deshabilitado.
- **No hay doble suscripción en el ciclo normal de reactivación** (OnDisable quita, OnEnable añade). Existe solo un riesgo teórico fuera de runtime normal (invocar `OnEnable` por reflexión dos veces sin `OnDisable`), que la prueba EditMode no ejerce según su comentario/uso actual.

---

## 2. Verificación punto por punto

### 2.1. Invocación segura de `DayNightVisualController.OnVisualStateChanged`
**Estado: OK.**

Evidencia (`DayNightVisualController.cs:592,598-622`):
- `UpdateDayNightVisuals` llama `NotifyVisualStateChanged(currentState, hour);` (ya no `?.Invoke` directo).
- `NotifyVisualStateChanged`:
  - toma `evt = OnVisualStateChanged` y sale si es `null`;
  - copia `evt.GetInvocationList()`;
  - por cada delegado: verifica tipo `Action<DayNightVisualState, float>`; si `listener.Target is UnityEngine.Object unityTarget && unityTarget == null` hace `continue` (omite Unity object destruido, usando null-check de Unity);
  - invoca dentro de `try/catch` y loguea warning por suscriptor.

Esto coincide con R34 de `AGENTS.md` (“recorrer `GetInvocationList()`, omitir instancias de `UnityEngine.Object` destruidas (`target == null`) y encapsular la llamada de cada delegado en un bloque `try-catch` individual”). Cubre tanto targets destruidos como excepciones de suscriptores vivos.

Nota: un listener con target no-Unity (p. ej. closure/lambda de prueba) no se filtra por el check de Unity y se invoca normalmente; correcto.

### 2.2. Desuscripción en `NightVariantController`
**Estado: OK (con detalle de defensa).**

Evidencia (`NightVariantController.cs:79-99`):
- `OnEnable`: `+= HandleClockTick` y `+= HandleVisualStateChanged`, luego `UpdateVisuals()`.
- `OnDisable`: `-= HandleClockTick` y `-= HandleVisualStateChanged`.
- `OnDestroy`: vuelve a hacer `-=` de ambos (defensa para cambios de escena / casos donde OnDisable no haya corrido antes de la destrucción).

La doble desuscripción es inocua en C# (`-=` sin suscripción previa no falla). La simetría OnEnable/OnDisable es la que evita fuga en ciclos normales de enable/disable.

### 2.3. Salto de destruidos en el handler
**Estado: OK (doble defensa).**

- Emisor: `NotifyVisualStateChanged` omite targets `UnityEngine.Object` destruidos antes de invocar (`DayNightVisualController.cs:614`).
- Receptor: `NightVariantController.UpdateVisuals(float hour)` retorna si `this == null` antes de tocar componente nativo (`NightVariantController.cs:126-133`).

La defensa del receptor es útil si el método se invoca por una ruta distinta al evento; para el evento, el emisor ya lo protege.

### 2.4. ¿Queda un suscriptor desuscrito antes de tiempo? (disable/enable)
**Estado: NO por suscripción; SÍ hay riesgo de estado visual stale por dedupe (hallazgo).**

- Suscripción: no queda “desuscrito antes de tiempo”. Flujo normal: `OnDisable` desuscribe → objeto inactivo (no recibe eventos, comportamiento esperado) → `OnEnable` vuelve a suscribir. Correcto.
- Reaplicación al reactivar: `OnEnable` llama `UpdateVisuals()` (`NightVariantController.cs:83`). **Pero** `UpdateVisuals(float)` tiene guardia de dedupe:
  - `if (_hasEvaluated && phase == _lastEvaluatedPhase && Mathf.Abs(hour - _lastEvaluatedHour) < 0.01f) return;` (`NightVariantController.cs:137-140`).
  - `_hasEvaluated/_lastEvaluatedPhase/_lastEvaluatedHour` no se limpian en `OnDisable` ni en `OnEnable`.

**Caso borde**:
1. Objeto activo a las 22:00 (Night) aplica sprite nocturno.
2. Se deshabilita (`OnDisable` desuscribe; caché queda en Night/22:00).
3. Mientras está deshabilitado, su `SpriteRenderer.sprite` cambia (reset de pool, swap manual, etc.).
4. Se reactiva a la misma hora/fase (`OnEnable` re-suscribe y llama `UpdateVisuals()`).
5. Dedupe detecta misma fase y misma hora → retorna sin reaplicar sprite. La suscripción ya está activa (sí recibirá cambios futuros), pero **el estado visual actual queda obsoleto hasta que cambie la fase/hora**.

Impacto: bajo/medio, dependiente de pooling o mutaciones mientras está inactivo; no reproduce el crash de pass109. Sí responde a la preocupación pedida por el usuario (“variantes que dejan de cambiar…” en el sentido de no refrescarse al reactivar en misma fase).

### 2.5. ¿La variante inicial al cargar sigue aplicándose?
**Estado: OK.**

Evidencia:
- `Awake` resuelve `daySprite/dawnSprite/sunsetSprite/nightSprite` desde el sprite actual/Resources (`NightVariantController.cs:40-77`).
- `OnEnable` llama `UpdateVisuals()` sin requerir tick previo (`:83`).
- `Start` vuelve a llamar `UpdateVisuals()` (`:101-104`).
- `UpdateVisuals()` (sin args) lee `WorldClockManager` si existe; si no, usa 12f (`:116-124`).
- La primera evaluación no queda bloqueada por dedupe porque `_hasEvaluated` inicia `false`.

Nota menor: la llamada de `Start` es redundante si fase/hora no cambió (la dedupe la hace barata); también sirve como reintento cuando la hora real difiere del default de 12h.

### 2.6. ¿Hay doble suscripción al reactivar?
**Estado: NO en ciclo normal; riesgo teórico solo por llamada manual/reflexión duplicada.**

- Ciclo normal Unity: `OnEnable` (+=) ↔ `OnDisable` (-=). Reactivar pasa por `OnDisable` antes del siguiente `OnEnable`, por lo que no se acumula.
- `OnDestroy` hace `-=` adicional: inofensivo.
- C# permite agregar el mismo delegado dos veces si se llama `+=` dos veces sin `-=` intermedio. No hay ruta de producción que haga esto en este componente.
- La prueba `QaNocheInteriorEditModeTests.LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight` invoca `OnEnable` por reflexión una sola vez (`:216-217`) con el comentario de que en EditMode no corrió sola; no evidencia doble invocación. Si alguna prueba/utilidad llamara `OnEnable` por reflexión sobre un componente ya habilitado, sí habría doble suscripción.
- Mitigación existente: aunque hubiera doble suscripción, `UpdateVisuals` deduplica por fase/hora y evitaría trabajo repetido la mayor parte del tiempo (no evita la doble llamada en sí).

---

## 3. Hallazgos y severidad

| ID | Severidad | Hallazgo | Evidencia |
|---|---|---|---|
| H1 | Baja/Media | Dedupe no se resetea en disable/enable: variante puede quedar stale al reactivar en misma fase/hora si el sprite cambió mientras inactivo. | `NightVariantController.cs:36-38,79-90,137-140` |
| H2 | Baja (consistencia/defensa) | Otros suscriptores de `OnVisualStateChanged` (`TimedLightProp`, `StreetLampController`, `WindowLightController`, `StallVisualStateController`) no tienen `OnDestroy` ni guardia `this == null`; el emisor ahora los protege de crash por target destruido, pero no se auto-limpian. | `TimedLightProp.cs:54-64`, `StreetLampController.cs:50-62`, `WindowLightController.cs:87-98`, `StallVisualStateController.cs:111-122` |
| H3 | Baja (consistencia, mismo patrón que H1) | `WindowLightController` y `StallVisualStateController` tienen dedupe similar (`_hasEvaluated/_lastEvaluated*`) sin reset en disable; podrían quedar stale al reactivar en misma fase/hora. | `WindowLightController.cs:36-38,87-98,132-135`, `StallVisualStateController.cs:56-59,111-122,154-159` |

Ninguno de H1-H3 invalida la corrección de pass109 para las dos fallas reportadas; H1 es el más directamente relacionado con la pregunta de reactivación.

---

## 4. Arreglo sugerido (mínimo, no aplicado)

Para H1 (solo si se decide tocar producción después de la pasada de pruebas):

```csharp
private void OnDisable()
{
    GameEvents.OnClockTick -= HandleClockTick;
    DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
    _hasEvaluated = false; // fuerza re-aplicación al reactivar, incluso si la fase/hora no cambió
}
```

Alternativa equivalente: resetear `_hasEvaluated = false` al inicio de `OnEnable` antes de `UpdateVisuals()`. No cambiar firmas públicas. No tocar SaveData/fórmulas/escenas/assets.

Para H2/H3: aplicar el mismo patrón defensivo (OnDestroy + reset de dedupe en OnDisable) de forma consistente en `WindowLightController`/`StallVisualStateController`/`TimedLightProp`/`StreetLampController` solo si se abre una pasada de hardening; fuera de alcance de este fix.

---

## 5. Conclusión

- **Fix pass109 revisado**: correcto para la causa raíz (invocación segura R34 + desuscripción/guardia en `NightVariantController`).
- **No se observó desuscripción temprana** en el ciclo normal.
- **Variante inicial**: se aplica.
- **Doble suscripción en reactivación normal**: no.
- **Riesgo residual a vigilar**: stale visual al reactivar en misma fase/hora por dedupe no reseteada (H1). Sugerencia mínima documentada; no aplicada por restricción de la tarea.
