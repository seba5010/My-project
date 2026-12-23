# FIX_P39 — Escurreplatos flotante y SetUp de suites de plaza

- **Tarjeta**: FIX_P39 (llega por brief; no existe una tarjeta con ese ID en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`).
- **Agente**: subq-savant (SubQ Savant 1.4 Free).
- **Fecha**: 2026-12-17.
- **Restricciones respetadas**: sin ejecutar Unity, sin compilar, sin tocar escenas `.unity`, arte, PNG, `.meta`, `SaveData.cs`; sin operaciones de Git (commit/push/reset/checkout/clean) ni borrado de archivos.
- **Coordinación**: no se tocaron `BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, HUD/táctil/misiones/level-up/day-summary, `EconomySimulator`, comerciantes, `DiningLayoutPlan` ni `QAGeometrico*`.

---

## A) El escurreplatos (`Prop_DishRack`) flota sobre el pasillo central

### Evidencia (02_Restaurant serializado, solo lectura)

- `Prop_DishRack` está en `m_LocalPosition: {x: 3.5, y: -9.695821}` con el mueble base `Prop_DishCounterBase` en `y = -10.173` y escala `(1.05, 1.5337931, 1)`.
- Su socket `Socket_escurridor` cuelga del mueble base con `localPosition.y = 0.31111082`.
- `-10.173 + 0.31111082 * 1.5337931 = -9.6958`; con origen de grilla `y = -12`, `floor(-9.6958 + 12) = 2`: el pivote (base) del escurridor cae en la **fila y=2**, dentro del corredor central que R15 prohíbe.
- En la misma fila sur, microondas, procesador y molino ya se asientan en el plano frontal de la cubierta (`KitchenRunContinuity.TryGetCounterSurface` dentro de `KitchenFurniturePresentation.Refresh`), no en un socket local escalado.

### Causa

`RestaurantSceneSetupEditor.SeatCountertopProp` calculaba siempre:

```csharp
targetY = host.position.y + socketLocalY * host.lossyScale.y;
```

El mueble base del escurridor tiene escala Y grande (`1.39 * 32 / 29`), así que un socket pensado en unidades locales se convertía en ~0.43 unidades de mundo y elevaba el prop al corredor. El socket no representa la cubierta real de una fila de cocina.

### Corrección

- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs`
  - `SeatCountertopProp`: si el anfitrión pertenece a una fila de mesón continuo (`KitchenRunContinuity.TryGetCounterSurface(host.transform.position, out float counterSurfaceY)`), la base del prop se coloca en ese plano (`targetY = counterSurfaceY`). Si no hay franja, se conserva el comportamiento anterior del socket declarado.
  - `EnsureCanonicalKitchenSupportProps`: antes de asentar el escurridor se reconstruye la franja con `KitchenRunContinuity.Install(force: true)` y se descarta en `finally` con `KitchenRunContinuity.Clear()`, para medir sin dejar visuales temporales en la escena.
- Resultado esperado en la pared sur: `surfaceY = (-12 + 1 + 1.31) - 0.5 = -10.19`, fila y=1, el mismo plano que los aparatos de encimera. En la pared norte sería `-6.19`.

> La escena `02_Restaurant.unity` no se modificó (prohibido). El valor serializado se corrige al ejecutar `Tools > Villa del Chef > Repair 02_Restaurant Scene Stations`.

### Prueba nueva

`Assets/_Projet/Scripts/Core/Editor/DishRackSeatingEditModeTests.cs` (categoría `VDC_COCINA_CONTINUA`):

1. `DishRack_OnSouthWall_SeatsOnCounterSurface_AndDoesNotInvadeCorridorRows`: monta un módulo real de fila sur en (19,1), mueble base en `(3.5, -10.173)` con la escala real y el socket real, y verifica que:
   - el socket escalado caería en y=2 (regresión del bug);
   - la base queda exactamente en el plano de cubierta de `KitchenRunContinuity`;
   - queda dentro de los bounds verticales del mueble;
   - su fila es y=1 y no invade y=2..4;
   - el `KitchenSurfaceAnchor` conserva el margen que reproduce el plano al re-snappear.
2. `DishRack_WithoutKitchenRun_KeepsDeclaredSocketPlane`: sin franja, el fallback al socket declarado sigue intacto.

---

## B) 13 pruebas de plaza fallan en SetUp: "Cannot create a new scene additively with an untitled scene unsaved"

### Causa

La guarda local `EnsureAdditiveSceneCreationAllowed` (introducida en FIX_P37) solo revisaba `SceneManager.GetActiveScene()`. Unity rechaza `NewScene(Additive)` si **cualquier** escena cargada no tiene título y está sin guardar, aunque no sea la activa (por ejemplo, la escena sin título que deja una suite anterior cargada en modo aditivo mientras otra escena guardada es la activa).

### Corrección

- Nuevo helper compartido `Assets/_Projet/Scripts/Core/Editor/EditModeSceneTestUtil.cs`:
  - Recorre `SceneManager.sceneCount` / `SceneManager.GetSceneAt(i)`.
  - Por cada escena cargada con `path` vacío: en batchmode crea una escena `Single` limpia y termina; en editor interactivo guarda solo las modificadas (`isDirty`) en `Temp/VDC_UntitledSceneBeforeEditModeTests_{i}.unity` y omite con `Assert.Ignore` si el guardado falla.
  - Las escenas con título no se tocan.
- Aplicado en:
  - `PlazaCompositionBuilderEditModeTests.cs` (SetUp; se eliminó la guarda local duplicada).
  - `PlazaV3AndSectorsEditModeTests.cs` (SetUp; se eliminó la guarda local duplicada).
  - `VicunaCity2026EditModeTests.cs` (SetUp; creaba `NewScene(Additive)` sin guarda).
  - `SceneSplitR1EditModeTests.cs` (SetUp; antes dependía de abrir una escena guardada en `Single`).

### Nota de alcance

`PlazaCompositionBuilder.SceneSplitR1.cs:229` también llama `NewScene(Additive)`, pero es un método batch de producción que abre una escena guardada en `Single` antes de crear la ciudad; no es una suite EditMode y el helper vive en el espacio de tests. Queda fuera de esta tarjeta (ver Pendientes).

---

## Archivos tocados

- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs` (A)
- `Assets/_Projet/Scripts/Core/Editor/DishRackSeatingEditModeTests.cs` (A, NUEVO)
- `Assets/_Projet/Scripts/Core/Editor/EditModeSceneTestUtil.cs` (B, NUEVO)
- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilderEditModeTests.cs` (B)
- `Assets/_Projet/Scripts/Core/Editor/PlazaV3AndSectorsEditModeTests.cs` (B)
- `Assets/_Projet/Scripts/Core/Editor/VicunaCity2026EditModeTests.cs` (B)
- `Assets/_Projet/Scripts/Core/Editor/SceneSplitR1EditModeTests.cs` (B)
- `Reports/L4_12/LANZ/FIX_P39.md` (este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (una entrada al final)

Sin cambios en escenas `.unity`, PNG, `.meta`, `SaveData.cs` ni operaciones de Git.

## Supuestos

- El plano de apoyo correcto del escurridor es el mismo de los aparatos de encimera: borde frontal de la cubierta (`topY - CounterSurfaceInset`), dentro de la fila y=1, no el tope visual del sprite del gabinete.
- En batchmode no hay trabajo humano que conservar en escenas sin título; en interactivo se guardan en `Temp` antes de continuar.
- La fila de mesón continuo existe en la escena cuando `KitchenRunContinuity.Install` encuentra los módulos de cocina ya configurados (ambas rutas de `EnsureCanonicalKitchenSupportProps` los configuran antes).

## Pendientes

- Compilar y ejecutar las suites EditMode (no hay Unity en esta sesión): `DishRackSeatingEditModeTests`, `KitchenContinuityEditModeTests`, `KitchenSurfaceAnchorEditModeTests`, `FurnitureSocketEditModeTests`, `PlazaCompositionBuilderEditModeTests`, `PlazaV3AndSectorsEditModeTests`, `VicunaCity2026EditModeTests` y `SceneSplitR1EditModeTests`.
- Ejecutar `Tools > Villa del Chef > Repair 02_Restaurant Scene Stations` para reasentar el escurridor en la escena real y repetir la captura de cocina.
- Decidir si el método batch `SplitRestaurantAndCityBatch` necesita la misma guarda de escenas sin título (hoy abre una escena guardada en `Single`).
