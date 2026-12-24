# AUDIT_PRUEBAS_OMITIDAS — Auditoría de pruebas omitidas (skipped) EditMode

**Proyecto:** Villa del Chef (Unity 2022.3+, EditMode)  
**Fuente de entrada:** `Reports/L4_12/pass124/editmode.xml` (22 629 líneas)  
**Resultado del run:** `skipped="9"`, `inconclusive="0"`  
**Ámbito:** solo lectura/reporte. No se modificó código, assets, scenes ni save data.  
**Reglas aplicables:** R18 (audio en tiempo real debe verificar `Application.isBatchMode` / ausencia de hardware y omitir con `Assert.Ignore` graceful en CI/batch), R30 (ejecutores de batch no llaman `EditorApplication.Exit()` directamente).

---

## 1. Resumen ejecutivo

De las pruebas EditMode ejecutadas en `pass124`, **9 resultaron omitidas (`Skipped`/`Ignored`)** y 0 inconclusas. Todas las omisiones tienen un `Assert.Ignore` explícito en el código fuente o un motivo grabado en el XML.

Clasificación:
- **8 pruebas son omisiones legítimas por batchmode / falta de hardware de audio** (cumplen R18). No requieren cambio de código; su reactivación solo tendría sentido si el runner de CI provee dispositivo de audio real, lo cual no es el caso estándar.
- **1 prueba es candidata a "esconde algo"**: `QaDatosRecetasEditModeTests.T3_Recetas_TienenTiempoYPrecioMayoresQueCero`, que usa `Assert.Ignore` porque 37 recetas intermedias tienen `sellPrice = 0` por diseño, en lugar de particionar la aserción en dos (platos finales precio > 0; intermedias pueden ser 0).

No se encontró ningún `[Ignore(` a nivel de atributo; todas las omisiones son `Assert.Ignore` condicional en tiempo de ejecución.

---

## 2. Inventario de pruebas omitidas

| # | Prueba (fullname) | XML | Código fuente (Assert.Ignore) | Motivo en XML | Clasificación |
|---|-------------------|-----|-------------------------------|---------------|---------------|
| 1 | `VillaDelChef.EditorTests.AudioPausaEditModeTests.Pause_And_Resume_HardwarePlayback_PreservesPositionAndStopsInPause` | L3102 | `AudioPausaEditModeTests.cs` L156 | Requiere salida de audio activa fuera de batchmode. | Legítima batchmode (R18) |
| 2 | `VillaDelChef.EditorTests.OwnerDecisionsEditModeTests.Pause_ResumesSamePositionForActiveSource(False)` | L10662 | `OwnerDecisionsEditModeTests.cs` L218-219 | Requiere salida de audio. | Legítima batchmode (R18) |
| 3 | `VillaDelChef.EditorTests.OwnerDecisionsEditModeTests.Pause_ResumesSamePositionForActiveSource(True)` | L10671 | `OwnerDecisionsEditModeTests.cs` L218-219 | Requiere salida de audio. | Legítima batchmode (R18) |
| 4 | `VillaDelChef.EditorTests.QaDatosRecetasEditModeTests.T3_Recetas_TienenTiempoYPrecioMayoresQueCero` | L13009 | `QaDatosRecetasEditModeTests.cs` L130-135 | 37 recetas intermedias `sellPrice=0` por diseño | **Esconde algo** — particionar aserción |
| 5 | `VillaDelChef.EditorTests.QaRadioEditModeTests.RadioPauseAndAudioPlayback_SkipsRealAudioInBatchmode` | L22280 | `QaRadioEditModeTests.cs` L149-151 | Entorno -batchmode sin hardware de audio activo; reproducción real omitida. | Legítima batchmode (R18) |
| 6 | `VillaDelChef.EditorTests.RadioElquiTimelineFunctionalQaTests.AudiusStream_LoadsAdvancesAndAcceptsSeek` | L22515 | `RadioElquiTimelineFunctionalQaTests.cs` L28-29 (`SetUp`) | La QA de radio requiere reproducción en tiempo real fuera de batchmode. | Legítima batchmode (R18) |
| 7 | `VillaDelChef.EditorTests.RadioElquiTimelineFunctionalQaTests.CcMixterStream_LoadsAndPlays` | L22525 | `RadioElquiTimelineFunctionalQaTests.cs` L28-29 (`SetUp`) | La QA de radio requiere reproducción en tiempo real fuera de batchmode. | Legítima batchmode (R18) |
| 8 | `VillaDelChef.EditorTests.RadioElquiTimelineFunctionalQaTests.LocalMp3_LoadsAdvancesPausesAndSeeks` | L22535 | `RadioElquiTimelineFunctionalQaTests.cs` L28-29 (`SetUp`) | La QA de radio requiere reproducción en tiempo real fuera de batchmode. | Legítima batchmode (R18) |
| 9 | `VillaDelChef.EditorTests.RadioElquiTimelineFunctionalQaTests.OpenverseStream_LoadsAndPlays` | L22545 | `RadioElquiTimelineFunctionalQaTests.cs` L28-29 (`SetUp`) | La QA de radio requiere reproducción en tiempo real fuera de batchmode. | Legítima batchmode (R18) |

**Conteo:** 9 omitidas en total; 8 legítimas por batchmode/audio, 1 por diseño de datos de recetas.

---

## 3. Detalle por prueba

### 3.1 AudioPausaEditModeTests.Pause_And_Resume_HardwarePlayback_PreservesPositionAndStopsInPause
- **Código fuente:** `Assets/_Projet/Scripts/Core/Editor/AudioPausaEditModeTests.cs`, línea 156:  
  `Assert.Ignore("Requiere salida de audio activa fuera de batchmode.");`
- **Motivo XML (L3102):** "Requiere salida de audio activa fuera de batchmode."
- **Clasificación:** Legítima batchmode (R18). La prueba necesita `AudioSource` con hardware real y comprueba posición de hardware; omite graceful en `-batchmode`.
- **Sugerencia de reactivación:** Ninguna en CI estándar. Solo en runners con dispositivo de audio real y sin `-batchmode`; de lo contrario mantener el `Assert.Ignore`.

### 3.2 OwnerDecisionsEditModeTests.Pause_ResumesSamePositionForActiveSource(False)
### 3.3 OwnerDecisionsEditModeTests.Pause_ResumesSamePositionForActiveSource(True)
- **Código fuente:** `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsEditModeTests.cs`, líneas 218-219:  
  `if (Application.isBatchMode || AudioSettings.outputSampleRate <= 0) Assert.Ignore("Requiere salida de audio.");`  
  (método parametrizado `[TestCase(false)] [TestCase(true)]`, línea 214-216)
- **Motivo XML:** "Requiere salida de audio." (ambos casos, L10662 y L10671)
- **Clasificación:** Legítima batchmode (R18) para ambos parámetros. La prueba reproduce un `AudioClip` generado y verifica que `Pause`/`Resume` preserven `timeSamples`; requiere `isPlaying` verdadero, lo cual no ocurre sin dispositivo de audio.
- **Nota defensiva:** existe un segundo `Assert.Ignore` en la línea 228 (`if (!source.isPlaying) Assert.Ignore("El editor no dispone de reproducción activa.");`) que **no disparó** en este run (no aparece en el XML); funciona como respaldo si el editor no logra iniciar reproducción.
- **Sugerencia de reactivación:** Ninguna en CI estándar; requiere audio hardware.

### 3.4 QaDatosRecetasEditModeTests.T3_Recetas_TienenTiempoYPrecioMayoresQueCero  ← ES CONDE ALGO
- **Código fuente:** `Assets/_Projet/Scripts/Core/Editor/QaDatosRecetasEditModeTests.cs`, líneas 130-135:  
  ```csharp
  if (intermediateZeroPrice.Count > 0)
  {
      Assert.Ignore(
          $"{intermediateZeroPrice.Count} recetas intermedias (prep_*, outputIngredient != null) tienen sellPrice = 0 por diseno...");
  }
  ```
- **Motivo XML (L13009):** 37 recetas intermedias `sellPrice = 0` por diseño (no se venden directamente).
- **Clasificación:** **Esconde algo**. La omisión no está motivada por batchmode ni por falta de hardware, sino por un dato de diseño (`sellPrice = 0` en 37 recetas intermedias `prep_*`). El `Assert.Ignore` tapa una desviación del nombre de la prueba ("TienenTiempoYPrecioMayoresQueCero").
- **Sugerencia de reactivación:** Dividir en dos aserciones en lugar de Ignore:
  1. Platos finales (`outputIngredient == null`): `cookTimeSeconds > 0` y `sellPrice > 0` → `Assert.IsEmpty` sobre `invalidCookTime` / `invalidDishPrice` (ya existe, líneas 127-128).
  2. Recetas intermedias (`outputIngredient != null`, `prep_*`): verificar únicamente `cookTimeSeconds > 0`; aceptar `sellPrice == 0` explícitamente con un `Assert.That(..., Is.Zero)` documentado por diseño.
  De esta forma la prueba deja de omitirse y documenta intencionalmente la excepción de precio cero en intermedias.

### 3.5 QaRadioEditModeTests.RadioPauseAndAudioPlayback_SkipsRealAudioInBatchmode
- **Código fuente:** `Assets/_Projet/Scripts/Core/Editor/QaRadioEditModeTests.cs`, líneas 149-151:  
  `if (Application.isBatchMode) { Assert.Ignore("Entorno -batchmode sin hardware de audio activo; reproducción real omitida."); }`
- **Motivo XML (L22280):** "Entorno -batchmode sin hardware de audio activo; reproducción real omitida."
- **Clasificación:** Legítima batchmode (R18).
- **Sugerencia de reactivación:** Ninguna en CI estándar.

### 3.6 RadioElquiTimelineFunctionalQaTests.AudiusStream_LoadsAdvancesAndAcceptsSeek
### 3.7 RadioElquiTimelineFunctionalQaTests.CcMixterStream_LoadsAndPlays
### 3.8 RadioElquiTimelineFunctionalQaTests.LocalMp3_LoadsAdvancesPausesAndSeeks
### 3.9 RadioElquiTimelineFunctionalQaTests.OpenverseStream_LoadsAndPlays
- **Código fuente:** `Assets/_Projet/Scripts/Core/Editor/RadioElquiTimelineFunctionalQaTests.cs`, `[UnitySetUp] SetUp()`, líneas 28-29:  
  `if (Application.isBatchMode) Assert.Ignore("La QA de radio requiere reproducción en tiempo real fuera de batchmode.");`  
  (SetUp se ejecuta antes de cada prueba del fixture; también tiene Ignores en L31-32 "No hay salida de audio habilitada" y L47-48 "El reloj DSP no avanza", que no dispararon en este run porque la primera condición ya omite en batchmode.)
- **Motivo XML:** "La QA de radio requiere reproducción en tiempo real fuera de batchmode." (L22515, L22525, L22535, L22545)
- **Clasificación:** Legítima batchmode (R18) para las 4. Requieren `EnterPlayMode`, `AudioListener`, `AudioSettings.dspTime` avanzando y streams de red reales (Audius / ccMixter / Openverse / mp3 local).
- **Sugerencia de reactivación:** Ninguna en CI estándar. Reactivar solo en estaciones de trabajo con red y audio hardware, fuera de `-batchmode`.

---

## 4. Metodología y notas

1. Se leyó `Reports/L4_12/pass124/editmode.xml` y se contaron los atributos `skipped="9"`, `inconclusive="0"`.
2. Cada `test-case`/`test-suite` con `result="Skipped"` y `label="Ignored"` se rastreó por `fullname` hasta su método de prueba en `Assets/_Projet/Scripts/Core/Editor/*EditModeTests.cs`.
3. Se hizo grep de `\[Ignore\(` y `Assert.Ignore\(` sobre `Assets/_Projet/Scripts/**/*.cs`: se encontraron 21 `Assert.Ignore` en Editor scripts, de los cuales 9 dispararon como omisiones en este run. El resto no disparó porque sus condiciones no se cumplieron o sus pruebas no entraron en este run (ej. `OwnerDecisionsEditModeTests.cs:228`, `SaveManagerLifecycleEditModeTests.cs`, `RadioElquiTimelineFunctionalQaTests.cs:160/229`, etc.).
4. No se encontró ningún atributo `[Ignore(` a nivel de clase o método; todas las omisiones son `Assert.Ignore` condicional en runtime.
5. Cumplimiento R30 verificado por inspección: ninguna de estas pruebas invoca `EditorApplication.Exit()`; la terminación del batch corresponde al launcher raíz.

---

## 5. Conclusiones y recomendaciones

1. **8 de 9 omisiones son legítimas y esperadas** en entornos CI/batch sin hardware de audio (`Application.isBatchMode` / `AudioSettings.outputSampleRate <= 0`). Mantener el `Assert.Ignore` tal cual; no constituyen deuda de prueba.
2. **La omisión #4 (`T3_Recetas_TienenTiempoYPrecioMayoresQueCero`) se recomienda revisar:** reemplazar el `Assert.Ignore` por dos aserciones particionadas (platos finales con precio > 0; intermedias con precio = 0 aceptado por diseño), para que la prueba deje de omitirse y el nombre de la prueba sea honesto con lo que valida.
3. No se realizaron cambios de código ni de assets en esta tarea (solo lectura/reporte), por lo que no hay riesgos de regresión derivados de esta auditoría.
