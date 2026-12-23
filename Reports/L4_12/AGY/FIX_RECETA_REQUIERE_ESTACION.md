# Fix: aviso "Requiere: <estación>" en el Recetario/Carta del teléfono

**Tipo:** cambio mínimo de UI (sin ejecutar Unity, sin Git de escritura, sin tocar arte ni escenas).
**Fecha:** 2026-12-20.
**Origen:** `Reports/L4_12/AGY/AUDIT_RECETAS_NIVEL.md` §5.2 (6 recetas desbloqueadas cuya estación no está en la cocina inicial).

---

## Qué se cambió

Cuando una receta está **desbloqueada** pero el restaurante **no tiene ninguna estación activa capaz de cocinarla**, el teléfono muestra una línea pequeña:

```
Requiere: Juguera
```

No se cambió el desbloqueo de recetas ni la elegibilidad de pedidos (`IsRecipeOrderable` conserva exactamente el mismo comportamiento).

### Archivos

| Archivo | Líneas | Cambio |
|---|---|---|
| `Assets/_Projet/Scripts/Managers/RecipeManager.cs` | 319-356 | Se extrajo la comprobación de estación disponible de `IsRecipeOrderable` a un método público reutilizable `HasAvailableStationFor(RecipeSO)`. `IsRecipeOrderable` ahora termina con `return HasAvailableStationFor(recipe);` |
| `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` | 162-171 | Helper `MissingStationRequirement(recipe)` que devuelve `"Requiere: <estación>"` o `null`. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` | 104-150 | Fila del Recetario: si hay aviso, la fila crece de 100 a 132 px y se agrega la etiqueta de 15 pt. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` | 281-282 | Hoja de receta: línea bajo "PREPARACIÓN". |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | 1460-1461, 1505-1506 | Carta del restaurante: la tarjeta crece de 144 a 172 px y se agrega la etiqueta. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | 1555-1556 | Detalle del plato: línea bajo el estado de desbloqueo. |

## Reutilización de la lógica existente (sin duplicar reglas)

`HasAvailableStationFor` es el mismo bloque que antes filtraba pedidos:

- Recorre `CookingStation.allActiveStations` y acepta si `ProductionProfiles.CanCook(station.stationType, recipe.requiredStation)`.
- Luego evalúa `ApplianceWorkstation.Active` contra las `CraftingRecipeSO` (`availableInRecipeBook`, `outputKind == PreparedDish`, `resultDish.recipeID == recipe.recipeID`, nivel, `ProductionRecipeValidation.Valid` y `AcceptsCraft`).

Por eso **Horno Industrial sigue cubriendo Horno** (`ProductionContracts.cs:11-13`): `rec_apple_pie`, `rec_hallulla`, `rec_pizza`, etc. no muestran aviso. Las que sí lo muestran son las 6 del informe: `rec_bebida_frutilla`, `rec_bebida_mandarina`, `rec_bebida_manzana` (Juguera), `rec_cafe` (Cafetera), `rec_te` (Hervidor) y `rec_tostadas` (Tostadora).

## Detalles de seguridad y presentación

- **Null-safe:** `MissingStationRequirement` sale con `null` si la receta o `RecipeManager.Instance` faltan; `HasAvailableStationFor` sale con `false` si la receta es `null`. Se usan patrones null-safe ya presentes en el archivo.
- **Sin falsos avisos fuera del restaurante:** si no hay estaciones cargadas (p. ej. en `05_Vicuna`), no se muestra el aviso, porque no se puede afirmar que falte la estación.
- **Solo recetas desbloqueadas:** el aviso no aparece en recetas bloqueadas (esas ya muestran "Pendiente · nivel N" o su razón de desbloqueo).
- **R27:** fuente de 15 pt (≥ 14), color cálido oscuro (`GoldenTitle`, RGB 0.48/0.28/0.09), alto de fila ampliado para evitar truncado y sin solapamiento.

## Verificación (grep, sin Unity)

- `grep "HasAvailableStationFor"` → definición en `RecipeManager.cs:334` y usos en `RecipeManager.cs:326`, `PhoneUIController.RecipeBook.cs:170`.
- `grep "stationRequirement"` → 4 puntos de UI: fila y hoja del recetario, tarjeta y detalle de la carta.
- `grep "MissingStationRequirement"` → helper único en `PhoneUIController.RecipeBook.cs:164` (misma clase parcial que la Carta).
- Miembros usados ya existentes: `CookingStation.allActiveStations` (`CookingStation.cs:56`), `ApplianceWorkstation.Active` (`ApplianceWorkstation.cs:20`), `DishStationName` (`PhoneUIController.cs:1624`), `RecipeManager.IsRecipeUnlocked` (`RecipeManager.cs:269`).

## Observaciones

- El aviso refleja la disponibilidad **actual** (estación activa, habilitada y colocada sobre superficie), igual que el filtro de pedidos. Si la estación existe pero está ocupada cocinando, no se muestra el aviso (solo se descarta `AwaitingSurface`, un estado estable de colocación).
- `ChefSpecialService.cs:338` conserva su propio `HasAvailableStationFor` privado (pre-data a este cambio, con otras reglas: estado `Idle`); no se tocó para no alterar pedidos/especiales.
- No se modificó ningún desbloqueo, precio, receta, pedido, arte ni escena.
