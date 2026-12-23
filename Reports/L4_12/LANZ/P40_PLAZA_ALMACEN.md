# P40_PLAZA_ALMACEN — SetUp de suites de plaza con NewSceneMode.Additive y Destroy del AlmacenVacioMsg en edit mode

- **Tarjeta**: P40_PLAZA_ALMACEN (llega por brief; no existe una tarjeta con ese ID en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`).
- **Agente**: lead (nvidia/nemotron-3.5-super-vl-120b-a12b via opencode).
- **Fecha**: 2026-12-17.
- **Restricciones respetadas**: sin ejecutar Unity, sin compilar, sin tocar escenas `.unity`, arte, PNG, `.meta`, `SaveData.cs`; sin operaciones de Git (commit/push/reset/checkout/clean) ni borrado de archivos; sin `EditorApplication.Exit()` en métodos de pruebas.
- **Coordinación**: no se tocaron `EditModeSceneTestUtil.cs`, `VicunaCity2026EditModeTests.cs`, `SceneSplitR1EditModeTests.cs` ni ningún otro test fuera de las dos suites de plaza y `BuildUI.cs`.

---

## A) `PlazaCompositionBuilderEditModeTests` y `PlazaV3AndSectorsEditModeTests` fallan en SetUp con "Destroy may not be called..." / escena sin título no guardada

### Evidencia (`Reports/L4_12/pass40/editmode.xml`)

- `PlazaCompositionBuilderEditModeTests`: 9/9 fallaron en SetUp (línea 40 del archivo, `NewSceneMode.Additive`).
- `PlazaV3AndSectorsEditModeTests`: 4/4 fallaron en SetUp (línea 30 del archivo, `NewSceneMode.Additive`).
- `SceneSplitR1EditModeTests`: 9/9 pasan (ya usa workaround de ancla: abre `00_Boot.unity` en `Single` primero). No se tocó.
- `VicunaCity2026EditModeTests`: 14/14 pasan (llama `EnsureAdditiveSceneCreationAllowed` antes de `Additive`). No se tocó.
- `SuperficiesEditModeTests.cs:200` (`StoringTable_DetachesSurfaceObject_AndReturnsTableToWarehouse`): fallaba con `Destroy may not be called from edit mode! Use DestroyImmediate instead.` por `AlmacenVacioMsg` (ver punto B). FIXED via Fix B.

### Causa

Ambas suites crean la escena de prueba con:

```csharp
testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
```

Unity 6 rechaza `NewScene(Additive)` cuando la escena actual es una escena sin título y sin guardar (la que deja una suite anterior o el estado vacío del editor). El TearDown usaba `CloseScene(testScene, true)`, que no cierra la única escena `Single` cargada y deja la suite bloqueada en la siguiente iteración.

### Corrección

- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilderEditModeTests.cs`
  - SetUp (línea 40): `NewSceneMode.Additive` → `NewSceneMode.Single`.
  - TearDown: `CloseScene(testScene, true)` → `EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)` (limpia siempre, no falla con la única escena `Single`).
- `Assets/_Projet/Scripts/Core/Editor/PlazaV3AndSectorsEditModeTests.cs`
  - SetUp (línea 30): `NewSceneMode.Additive` → `NewSceneMode.Single`.
  - TearDown: `CloseScene(testScene, true)` → `EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)`.

La protección de `EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed(...)` se conservó tal cual en ambas SetUp (no se tocó; sigue sin modificaciones).

> Nota: `SceneSplitR1EditModeTests` y `VicunaCity2026EditModeTests` ya pasan y no se modificaron.

---

## B) `SuperficiesEditModeTests` fallaba en `AlmacenVacioMsg` con "Destroy may not be called from edit mode"

### Evidencia

- `StoringTable_DetachesSurfaceObject_AndReturnsTableToWarehouse` (`SuperficiesEditModeTests.cs:200`) fallaba en `PopulateCatalog` de `BuildUI.cs` al intentar `Destroy(child.gameObject)` sobre el objeto `AlmacenVacioMsg` (creado en la línea 387 de `BuildUI.cs` como hijo de `itemsContainer`, eliminado por la siguiente llamada a `PopulateCatalog`).
- No existe ninguna llamada explícita a `Destroy(emptyMsg)` en el código; `PopulateCatalog` es el único sitio de destrucción implícita de ese objeto.

### Corrección

- `Assets/_Projet/Scripts/UI/BuildUI.cs` (línea 253, dentro de `PopulateCatalog()`):

```csharp
if (Application.isPlaying)
    Destroy(child.gameObject);
else
    DestroyImmediate(child.gameObject);
```

Se confirmó que `BuildUI.cs` tiene `using UnityEngine;` (línea 1 del archivo), por lo que `Application` y `DestroyImmediate` resuelven correctamente. `Application.isPlaying` distingue play mode (destroy normal) de edit mode/batch (DestroyImmediate).

---

## Archivos tocados

- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilderEditModeTests.cs` (SetUp línea 40, TearDown)
- `Assets/_Projet/Scripts/Core/Editor/PlazaV3AndSectorsEditModeTests.cs` (SetUp línea 30, TearDown)
- `Assets/_Projet/Scripts/UI/BuildUI.cs` (línea 253, rama `Application.isPlaying` / `DestroyImmediate`)
- `Reports/L4_12/LANZ/P40_PLAZA_ALMACEN.md` (este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (una entrada al final)

Sin cambios en escenas `.unity`, PNG, `.meta`, `SaveData.cs` ni operaciones de Git. Unity no se ejecutó en esta sesión (solo revisión estática).

---

## Supuestos

- `BuildUI.cs` compila con `using UnityEngine;` presente (verificado en la línea 1 del archivo), así que `Application.isPlaying` y `DestroyImmediate` resuelven sin usings adicionales.
- `NewSceneMode.Single` en `SetUp` es válido porque cada test crea su propia escena vacía; `SceneManager.SetActiveScene(testScene)` la deja activa para `BuildInScene`.
- `TearDown` con `NewScene(EmptyScene, Single)` no cierra específicamente `testScene` pero deja el entorno limpio para la siguiente suite, equivalente al comportamiento deseado sin tocar la única escena cargada.
- `EditModeSceneTestUtil.cs` permanece sin cambios (protección de editor interactivo intacta).

---

## Pendientes

- Compilar y ejecutar las suites EditMode en Unity 6 (no hay Unity en esta sesión): `PlazaCompositionBuilderEditModeTests` (9), `PlazaV3AndSectorsEditModeTests` (4), `SuperficiesEditModeTests` (incluyendo `StoringTable_DetachesSurfaceObject_AndReturnsTableToWarehouse`).
- Verificar que `pass40/editmode.xml` reporte 0 fallos en estas 3 suites tras la corrección.
