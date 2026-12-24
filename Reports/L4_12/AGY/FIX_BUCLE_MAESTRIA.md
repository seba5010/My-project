# FIX_BUCLE_MAESTRIA — Informe de Corrección

- **Fecha**: 2026-12-24
- **Tarea**: `FIX_BUCLE_MAESTRIA`
- **Estado**: Completado y verificado con `precompila.py` (0 errores)

---

## 1. Causa Raíz del Bucle Infinito

En [RecetasMaestriaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RecetasMaestriaEditModeTests.cs#L176-L188), el test `T2_BurntDish_CannotBeCollectedOrGrantMastery` ejecutaba:

```csharp
while (station.PreparationStep < station.PreparationStepCount)
    station.AdvancePreparation(station.PreparationStep);
```

Al revisar [CookingStation.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/CookingStation.cs#L312-L317):

```csharp
public bool CanAdvancePreparation => IsPreparingAtStation && currentState == StationState.Preparing && Time.time >= nextPrepTime;
public void AdvancePreparation(int step)
{
    if (!CanAdvancePreparation || step != PreparationStep) return;
    PreparationStep++; nextPrepTime = Time.time + 0.4f;
}
```

- Con 1 ingrediente y 1 utensilio, `PreparationStepCount` es `2` (`requiredIngredients.Count + Mathf.Max(1, ...)`).
- En la primera iteración (`step = 0`), `AdvancePreparation(0)` incrementa `PreparationStep` a `1` y fija `nextPrepTime = Time.time + 0.4f`.
- En EditMode dentro de un bucle síncrono, `Time.time` no avanza; por lo tanto, en la segunda iteración (`PreparationStep = 1 < 2`), `CanAdvancePreparation` evalúa `Time.time >= Time.time + 0.4f` (`false`) y `AdvancePreparation(1)` retorna sin avanzar, dejando el `while` en un bucle infinito.

---

## 2. Correcciones Realizadas

### 2.1. `RecetasMaestriaEditModeTests.cs`
En [RecetasMaestriaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RecetasMaestriaEditModeTests.cs#L176-L188):
- Se obtiene el campo privado `CookingStation.nextPrepTime` por reflexión (verificando que no sea `null`).
- Se reemplaza el `while` sin tope por un `for` acotado a `maxPrepIterations = 50` que reinicia `nextPrepTime = -1f` antes de cada `station.AdvancePreparation(station.PreparationStep)`, siguiendo el mismo patrón usado en `CookingTransactionEditModeTests.cs` y `UiCocinaHudFixEditModeTests.cs`.
- Si al terminar las 50 iteraciones `station.PreparationStep < station.PreparationStepCount`, falla explícitamente con `Assert.Fail(...)`.

### 2.2. Revisión de otros bucles `while` en las pruebas del día
Se buscó `while (` y `do {` / `for (;;)` en todos los archivos de prueba indicados (`RecetasMaestria`, `ContratarAyudante`, `PanelPersonal`, `PizarraComandas`, `CocinaUi`, `ReputacionPropinas`, `AperturaDia`, `HudMovil`, `FixTactil`, `AudioPausa`, `MenuOpciones`, `TelefonoApps`).
- El único otro `while` encontrado estaba en [AperturaDiaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/AperturaDiaEditModeTests.cs#L66-L77) (`TearDown`, `while (restoreActions.Count > 0)`).
- Se reemplazó por un bucle `for` con tope `maxRestoreIterations = 50` y `Assert.Fail(...)` si quedan acciones pendientes.

No se modificó código de producción.

---

## 3. Verificación

Ejecutado `python Reports/Dispatch/precompila.py` tras las ediciones finales:
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (147 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
- Código de salida: `0`
