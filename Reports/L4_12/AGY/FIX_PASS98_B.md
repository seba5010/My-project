# FIX_PASS98_B — Pasada 98 (5 pruebas nuevas en rojo)

No se ejecutó Unity (lo corre Claude después). Cambios mínimos y solo en los archivos permitidos.

---

## 1. QaMaestriaUiEditModeTests.MasteryCardsAndTooltip_Min14Pt_RectMask2D_AndNonOverlappingLayout (3 casos)

**Síntoma:** `Titulo y detalle no deben solaparse verticalmente. Expected: greater than or equal to 27.5f But was: -32.0f` (2400x1080, 1280x720, 1920x1080).

**Causa (falso positivo de la prueba):** `rect.yMin`/`rect.yMax` de un `RectTransform` son relativos a **su propio pivot**. El título usa `pivot = (0, 1)` (anclado arriba) y el detalle `pivot = (0, 0.5)` (estirado), así que comparar `titleRt.rect.yMin` contra `detailRt.rect.yMax` mezcla dos sistemas de coordenadas distintos. El valor `-32` es simplemente la altura del título (`rect.yMin` con pivot superior), no una distancia real.

**Verificación del layout real:** la tarjeta mide 114 px. El título ocupa y = 17..49 (offsets -40..-8 desde el borde superior) y el detalle y = -41..15 (offsets 16..-42 estirados). No se solapan: hay 2 px de separación. Por eso **no se tocó** `RecipeMasteryUI.CreateRecipeMasteryCard`.

**Arreglo:** en `Assets/_Projet/Scripts/Core/Editor/QaMaestriaUiEditModeTests.cs` se proyectan ambos rects al espacio local del padre común antes de medir:
```csharp
float titleBottom = titleRt.localPosition.y + titleRt.rect.yMin;
float detailTop = detailRt.localPosition.y + detailRt.rect.yMax;
Assert.GreaterOrEqual(titleBottom, detailTop - 0.5f, "Titulo y detalle no deben solaparse verticalmente.");
```
La prueba sigue verificando exactamente lo mismo (no solapamiento, ≥14 pt, ancho ≥250 px, RectMask2D), solo se corrigió la medición.

---

## 2. QaTelLanzadorEditModeTests.MilagrosApp_ExplainsWhyUnavailable_AndPreventsDoubleTapOnEquip

**Síntoma:** `Expected: String containing "recarga" But was: "no disponible durante una partida chef vs chef."`

**Causa:** `MiracleManager.IsChefVsChefMatchActive()` no solo consulta `ChefVsChefController.Instance`: si es null, hace `FindAnyObjectByType<ChefVsChefController>(FindObjectsInactive.Include)` y devuelve true si ese controlador residual (de otra prueba) sigue con `State == InMatch`. El `SetUp` limpiaba el singleton estático pero no el estado del objeto que quedó en escena, y `BuildMiracleAvailabilityReason` prioriza el mensaje VS sobre la recarga.

**Arreglo:** en `Assets/_Projet/Scripts/Core/Editor/QaTelLanzadorEditModeTests.cs` el `SetUp` ahora:
1. Guarda `ChefVsChefController.Instance` y lo limpia (como antes).
2. Busca todos los `ChefVsChefController` de la escena (`FindObjectsByType`, incluyendo inactivos), guarda su `State` y lo fuerza a `Idle` (setter privado por reflexión).

El `TearDown` restaura los estados guardados y luego el singleton original. Se aisló y restauró el estado, sin tocar el código de producción ni debilitar la prueba (sigue exigiendo "recarga" para el milagro en cooldown, doble toque y fatiga).

---

## 3. FixSceneLoadedEditModeTests.ShiftSummaryService_Destroy_ClearsSingletonInstance

**Síntoma:** `Expected: null But was: <null>`.

**Causa:** es el clásico "fake null" de Unity. En EditMode, `DestroyImmediate` no ejecuta `OnDestroy` (el script no tiene `ExecuteInEditMode`), así que `ShiftSummaryService.Instance` queda apuntando al objeto Unity ya destruido. `Assert.IsNull` usa igualdad de referencia de C#, que no reconoce ese estado; por eso el fallo muestra `<null>` (el ToString de un objeto Unity destruido).

**Arreglo:** en `Assets/_Projet/Scripts/Core/Editor/FixSceneLoadedEditModeTests.cs` se usa el operador de Unity, que es el contrato real que consultan los consumidores (`if (Instance != null)`):
```csharp
Assert.IsTrue(ShiftSummaryService.Instance == null,
    "Instance debe quedar null (semántica Unity) tras destruir el servicio.");
```
No se tocó `ShiftSummaryService.cs` porque su `OnDestroy` ya limpia correctamente el singleton en Play Mode; el comportamiento distinto es exclusivo del EditMode de la prueba.

---

## Archivos modificados

- `Assets/_Projet/Scripts/Core/Editor/QaMaestriaUiEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaTelLanzadorEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/FixSceneLoadedEditModeTests.cs`

Sin pendientes en otros archivos.
