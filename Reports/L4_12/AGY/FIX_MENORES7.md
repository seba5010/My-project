# Fix Menores 7 (R7-1 / R7-2)

Fecha: 2026-12-21  
Alcance: correccion minima de `R7-1` y `R7-2` reportados en `Reports/L4_12/AGY/REVIEW_CAMBIOS_7.md`. No se ejecuto Unity ni se compilo.

## R7-1 — `ApplySprite` ya no oculta chrome UI cuando falta el sprite

- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:860-868`
- **Cambio:** `ApplySprite` ahora recibe el parametro opcional `disableIfMissing = false` (firma privada, sin cambio de API publica). Solo deshabilita el `Image` cuando falta el sprite y el llamador lo pide explicitamente (`sprite != null || !disableIfMissing`).
- **Efecto:** los fondos, badges y botones que usan `ApplySprite` (badge `:291`, card `:492`, boton de accion `:501`, fila de mensaje `:578`, seleccion de fila `:680`) conservan su rectangulo de color si el recurso de sprite es `null`.
- **Avatares/retratos (R27):** no se modificaron; siguen con manejo manual y se ocultan cuando no hay retrato (`:403-407`, `:617-621`, `:687-703`).

## R7-2 — `RemoveItem` rechaza IDs vacios/en blanco con amount > 0

- **Archivo:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:195-198`
- **Cambio:** se separo la guarda: `amount <= 0` conserva el no-op exitoso (`return true`); si el `itemID` es vacio/en blanco y `amount > 0` devuelve `false`. El resto del flujo (conteo normalizado, remocion y eventos) queda igual.
- **Firma publica:** sin cambios (`public bool RemoveItem(string itemID, int amount)`).

## Test EditMode agregado (R7-2)

- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/InventoryLoadSanityEditModeTests.cs:154-172`
- **Test:** `RemoveItem_ReturnsFalseForBlankIdWhenAmountPositive_AndKeepsNoOpForNonPositiveAmount`
- **Cobertura:** valida que `""`, `"   "` y `null` con `amount > 0` devuelven `false` y no alteran el inventario; y que los mismos IDs con `amount <= 0` conservan el comportamiento actual (`true`, no-op).

## Verificacion estatica

- Revisados usings de los 3 archivos tocados; no se agregaron tipos nuevos que requieran imports adicionales.
- No se modificaron firmas publicas.
- No se tocaron otros archivos, arte, escenas ni sistemas fuera del alcance.
- No se ejecuto Unity, compilacion ni tests (restriccion del encargo).
