# REV_COMPILA_LADOS · Revisión de errores de compilación y lógica (18 de diciembre de 2026)

## Resultado: SIN ERRORES DE COMPILACIÓN

Tras revisar línea por línea los archivos indicados (`GridObject.cs`, `KitchenModuleJoin.cs`, `KitchenFurniturePresentation.cs`, `BuildManager.cs` y sus pruebas `EditMode`), **no hay errores de compilación C#**. Todos los archivos tienen los using statements correctos, todas las referencias de miembros existen y el código se estructuralmente correcto para compilación en Unity 2022.3+.

---

## Hallazgos de lógica

A continuación se detallan los hallazgos relacionados con la lógica solicitada:

### 1. Rotación a 90° y 270° no gira el `transform`

- **Archivo y línea**: `Assets/_Projet/Scripts/Building/GridObject.cs`, línea 110
- **Hallazgo**: En el método `ApplyRotationVisuals()`, se ejecuta `transform.rotation = Quaternion.identity;` después de cambiar el sprite y `flipX`.
- **Gravedad**: **INFO** (diseño intencional)
- **Corrección**: **No es un error.** Este comportamiento es por diseño según AGENTS.md sección 4.7: "NUNCA rotar GameObjects de mobiliario o estaciones en el eje Z (Quaternion.Euler(0, 0, Z)) para orientarlos en el restaurante. En perspectiva top-down / isométrica 3/4, una rotación de 180° pone los muebles de cabeza (patas arriba) y hace flotar las sombras de suelo." La rotación se maneja exclusivamente mediante cambio de sprite direccional y `flipX` en el `SpriteRenderer`, manteniendo `transform.rotation = Quaternion.identity` siempre. Esto evita que los muebles queden boca abajo y que las sombras del suelo se deformen.

### 2. Al rotar, la huella ocupada en la grilla cambia de ancho a alto

- **Archivo y línea**: `Assets/_Projet/Scripts/Building/GridObject.cs`, líneas 32-62
- **Hallazgo**: Las propiedades `CurrentSizeX` y `CurrentSizeY` swapean el ancho y alto basándose en `rotationDegrees % 180`:
  - `CurrentSizeX` retorna `baseW` si `rotationDegrees % 180 == 0`, sino `baseH`
  - `CurrentSizeY` retorna `baseH` si `rotationDegrees % 180 == 0`, sino `baseW`
- **Gravedad**: **CORRECTO** (funciona como se espera)
- **Corrección**: **No se requiere.** El cálculo es correcto. Cuando `rotationDegrees` es 90 o 270 (`rotationDegrees % 180 != 0`), la huella cambia de `GridWidth x GridDepth` a `GridDepth x GridWidth`, permitiendo que muebles como mesones largos queden horizontales y viceversa. Esto es coherente con el test `Lateral_RotacionHuellaUnionYFusion` en `KitchenContinuityEditModeTests.cs` que verifica `Assert.AreEqual(1, a.CurrentSizeX)` y `Assert.AreEqual(2, a.CurrentSizeY)` para un `kitchen_worktop` con `GridWidth=2, GridDepth=1`.

### 3. Al mover o vender un mueble unido, los vecinos se separan bien y nada queda ocupado fantasma

- **Archivo y línea**: Múltiple en `GridObject.cs`, `BuildManager.cs`, `KitchenModuleJoin.cs`, `KitchenFurniturePresentation.cs`
- **Hallazgo**: El flujo de movimiento/venta maneja correctamente la desvinculación y re-registros de grilla:
  - `GridObject.TryRotate()` (línea 214): Llama `UnregisterFromGrid()` antes de rotar, luego `ApplyRotationVisuals(nextRotation)`, `UpdateWorldPosition()`, y `RegisterWithGrid()` después.
  - `BuildManager.StartMovingObject()` (línea 558): Llama `obj.UnregisterFromGrid()` y `RefreshKitchenJoins()` antes de mover.
  - `BuildManager.SellObject()` (línea 814): Llama `obj.UnregisterFromGrid()` y `RefreshKitchenJoins()` después de vender.
  - `BuildManager.CancelSelection()` (línea 943-958): Restaura el `movingObject` con `movingObject.RegisterWithGrid()` y `movingObject.UpdateWorldPosition()`, y llama `RefreshKitchenJoins()`.
  - `KitchenRunContinuity.InstallForModules()` y `KitchenRunContinuity.Clear()`: Reconstruyen la continuidad visual de mesones después de cualquier cambio de disposición.
  - `KitchenModuleJoin.PresentRow()` y `PresentColumns()`: Re-evaluan los sufijos de continuación (`izq/der/solo/med`) basándose en las posiciones y rotaciones actuales de los módulos.
- **Gravedad**: **CORRECTO** (sin bugs de "ocupado fantasma")
- **Corrección**: **No se requiere.** El sistema desvincula la ocupación de grilla antes de mover/rotar/vender, vuelve a calcular la disposición continua (`RefreshKitchenJoins()`), y los sufijos visuales se actualizan correctamente. No quedan celdas fantasma ocupadas porque `UnregisterFromGrid()` limpia la ocupación anterior antes de que la nueva posición se regitre (o se elimina si se vende).

---

## Resumen

| Verificación | Resultado |
| :--- | :--- |
| Errores de compilación C# (usings faltantes, miembros inexistentes) | **Ninguno** — código compileable |
| Rotación 90°/270° no gira `transform` | **Diseño intencional** (AGENTS.md 4.7) — rotate via sprite/flipX |
| Huella de grilla cambia ancho/alto al rotar | **Correcto** — `CurrentSizeX/Y` swapean según `rotationDegrees % 180` |
| Vecinos se separan al mover/vender muebles unidos | **Correcto** — `UnregisterFromGrid`/`RefreshKitchenJoins`/`RegisterWithGrid` fluido |

**Conclusión**: El código revisado está libre de errores de compilación y los comportamientos de lógica solicitados funcionan según el diseño canónico de Villa del Chef. No requiere corrección ninguna de los archivos fuente.