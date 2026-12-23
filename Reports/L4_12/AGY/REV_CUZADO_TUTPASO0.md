# REV_CUZADO_TUTPASO0 — Revisión cruzada de FIX_TUTORIAL_PASO0

**Fecha:** 2026-12-23
**Modo:** Solo lectura. No se modificó ningún archivo del proyecto salvo este informe. No se ejecutó Unity.
**Trabajo revisado:** `Reports/L4_12/AGY/FIX_TUTORIAL_PASO0.md`
**Archivos auditados:**
- `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs`

---

## Veredicto

No hay bugs críticos que rompan la compilación ni que bloqueen clics. El resaltado no bloquea la interacción y los accesos nuevos son null-safe en los puntos que se pedían revisar. Sí hay:

- **2 bugs reales de producto** (1 medio, 1 bajo): el autocompletado puede saltarse el Paso 0 con una orden antigua cuyo stock real ya no existe, y el resaltado puede quedar visible si `TutorialManager.Instance` es null.
- **1 código muerto**: `TryCompletePhonePurchaseStepFromStock()` no tiene ningún llamador; el informe de Antigravity sugiere que está integrado en `Start`/`ResolveEffectiveStep` y no lo está.
- **Varias debilidades reales en las pruebas**: la matriz de 3 resoluciones es redundante, la prueba del pack inicial no cruza orden+stock, y falta aislamiento de estáticos.

---

## Bugs reales

### B1 (Media) El autocompletado puede saltar el Paso 0 sin stock real de la compra

**Archivo:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:183` (dentro de `HasDeliveredPhonePurchaseWithStock`, líneas 165-189).

**Evidencia verificada:**
- `HasDeliveredPhonePurchaseWithStock()` basta con encontrar una orden `Entregado`, `quantity > 0` y `inv.GetItemCount(order.itemID) > 0`.
- Las órdenes `Entregado` **nunca se eliminan**: `ExecuteClaim` deja la orden en `Entregado` (`PhoneShopService.cs:635`) y la orden Directa nace `Entregado` (`PhoneShopService.cs:320`). `ClearDeliveredOrders()` (`PhoneShopService.cs:742`) no tiene ningún llamador en `Assets/_Projet/Scripts`.
- El stock consultado puede venir de otra fuente distinta de esa compra. El pack inicial entrega `ing_meat`, `ing_potato`, `ing_tomate_picado`, etc. (`RestaurantBootstrap.cs:1104-1111`), y varios son comprables (`ing_meat.asset` buyPrice 18, `ing_potato.asset` buyPrice 5, `ing_tomate_picado.asset` buyPrice 6). Además `InventoryManager.NormalizeItemID` hace alias `ing_meat`/`ing_carne_vacuno` → `meat` (`InventoryManager.cs:156-160`).

**Reproducción concreta:** partida con pack inicial (`5 ing_meat`) y una orden antigua `Entregado` de `ing_meat` cuya carne ya se consumió. Al cargar con `tutorialStep = 0`, `Start()` llama a `ResolveEffectiveStep` (`TutorialManager.cs:95` y 238-243), que salta a `CookFirstDish` solo porque quedan las 5 carnes del pack inicial. Lo mismo aplica a `ing_tomate_picado`/`ing_cebolla_picada` y a stock de cosecha/otras compras del mismo ID normalizado.

**Arreglo sugerido (sin tocar `SaveData`):**
1. Al consumir una orden para avanzar (tanto en `HandlePhoneShopDelivered` como en el autocompletado), retirarla de `phoneShopOrders` (o dejar `quantity = 0`) para que no pueda reutilizarse.
2. Exigir `inv.GetItemCount(order.itemID) >= order.quantity` en vez de `> 0`.
3. Opcional: excluir los IDs del pack inicial desde una constante compartida con `RestaurantBootstrap`, o mover la señal de "compra hecha" a un flag en la propia orden. Sin cambiar el esquema de `SaveData`, la opción 1 es el cambio mínimo que acota el falso positivo a una sola vez.

> Nota: la prueba 4 (`FixTutorialPaso0EditModeTests.cs:210-241`) no cubre este caso porque pone stock de `ing_tomate_picado`/`ing_cebolla_picada` pero la orden `Entregado` es de `ing_choclo` sin stock. Nunca cruza una orden con el stock que sí existe.

### B2 (Baja) El resaltado puede quedar visible si `TutorialManager.Instance` es null

**Archivo:** `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:184-190`.

**Evidencia:**
```csharp
if (TutorialManager.Instance != null &&
    (!TutorialManager.Instance.isTutorialActive ||
     TutorialManager.Instance.currentStep != TutorialStep.HarvestFirstCrop))
{
    Hide();
    return;
}
```
Si el manager se destruye (o nunca se instancia) mientras `guidingPhone == true`, `RefreshPhoneTarget` se ejecuta cada 0.25 s desde `Update` (línea 310) y nunca llama a `Hide()`: la flecha y el pulso del teléfono quedan visibles indefinidamente. Con el manager presente el guard sí funciona correctamente.

**Arreglo sugerido:** tratar null como "fuera del paso":
```csharp
var tm = TutorialManager.Instance;
if (tm == null || !tm.isTutorialActive || tm.currentStep != TutorialStep.HarvestFirstCrop)
{
    Hide();
    return;
}
```

### B3 (Baja) El autocompletado del `Start` es de una sola pasada y falla en silencio si `InventoryManager.Instance` es null

**Archivo:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:95-100` y 168-170.

**Evidencia:** `HasDeliveredPhonePurchaseWithStock()` devuelve `false` si `inv == null` (correcto, sin NRE), pero nadie reintenta después: `TryCompletePhonePurchaseStepFromStock()` no tiene llamadores y `RefreshPhoneTarget` no vuelve a evaluar el stock. En el bootstrap normal `InventoryManager` existe antes de los `Start`, así que el riesgo es bajo; en escenas o tests con orden distinto el paso simplemente no se autocompleta.

**Arreglo sugerido:** invocar `TryCompletePhonePurchaseStepFromStock()` desde `RefreshPhoneTarget()` (o al abrir el teléfono) en vez de confiar solo en `Start`.

### B4 (Baja) `TryCompletePhonePurchaseStepFromStock()` es código muerto y el informe lo da por integrado

**Archivo:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:191-197`.

**Evidencia:** grep sobre `Assets/_Projet/Scripts` solo encuentra su definición; ninguna UI, manager ni prueba lo llama. El informe `FIX_TUTORIAL_PASO0.md:21` dice que se integró en `ResolveEffectiveStep()` y `Start()`, pero `ResolveEffectiveStep` (238-243) llama directamente a `HasDeliveredPhonePurchaseWithStock()`.

**Arreglo sugerido:** usarlo donde corresponde (ver B3) o eliminarlo; y agregar una prueba que lo ejercite si se mantiene.

---

## Pruebas que no prueban lo que dicen

### P1 (Media) La matriz de 1280x720 / 1920x1080 / 2400x1080 es la misma prueba repetida

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs:103-105`.

**Evidencia:** el ancho del panel sale de `TutorialUI.PanelWidth()` (`TutorialUI.cs:594-599`), que hace `Clamp(parent.rect.width - 32, 320, 880)`. Para 1280, 1920 y 2400 el resultado es 880 en los tres casos, y `compact = layoutWidth < 800` nunca se activa. Los tres `TestCase` ejercitan exactamente la misma rama; el caso "móvil 2400x1080" no prueba la ruta compacta de móvil. Además no hay `CanvasScaler` en el arreglo de prueba, así que el `scaleFactor` tampoco representa un móvil real.

**Arreglo sugerido:** agregar un caso angosto (p. ej. 800x600 o 720x1280) que fuerce `compact`, o crear un `CanvasScaler` con la resolución de referencia real y verificar `PanelWidth()`.

### P2 (Media) La prueba del "starter pack" no cruza pack inicial con orden entregada

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs:210-241`.

**Evidencia:** agrega `ing_tomate_picado`/`ing_cebolla_picada` al inventario, una orden `EnCamino` (`ing_palta`) y una orden `Entregado` de `ing_choclo` sin stock. Pasa aunque el detector no distinga el pack inicial, porque ninguna orden `Entregado` coincide con los ítems del pack. Es exactamente el caso B1 el que falta.

**Arreglo sugerido:** añadir un caso con orden `Entregado` de un ítem del pack inicial (`ing_meat`) y stock del pack, y decidir/assertear el comportamiento esperado.

### P3 (Media) Falta aislamiento de estáticos en la prueba del indicador

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs:134-187` (y `SetUp`/`TearDown`, 54-95).

**Evidencia:** `RefreshPhoneTarget` depende de `TutorialManager.Instance` (`TutorialTargetIndicator.cs:184-190`), pero esta prueba no fija `TutorialManager._instance` a un estado conocido; si otra fixture deja un manager inactivo o en otro paso, el resaltado se oculta y fallan los asserts. `ExpansionManager.Instance`, del que depende `QuestManager.IsCropsExpansionUnlocked()`, tampoco se guarda/restaura. Es una prueba dependiente del orden de ejecución.

**Arreglo sugerido:** crear/fijar un `TutorialManager` activo en `HarvestFirstCrop` (o forzar `_instance = null`) y restaurar `ExpansionManager.Instance` en `TearDown`.

### P4 (Baja) `SetStatic(..., "Instance", ...)` sobre `PhoneUIController` no hace nada

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs:150` y `84`.

**Evidencia:** `PhoneUIController.Instance` es una propiedad de solo get respaldada por el campo estático `active` (`PhoneUIController.cs:38-54`). `SetStatic` no encuentra el campo `Instance` y la propiedad no tiene setter, así que se ignora en silencio. La prueba pasa solo porque el getter hace `FindAnyObjectByType`. Además `SetStatic` nunca falla ni avisa cuando el miembro no existe.

**Arreglo sugerido:** fijar el campo `active` por reflexión o exponer un setter de test, y hacer que `SetStatic` assertee que el miembro existe.

### P5 (Baja) No se prueba que el resaltado se oculte al cambiar de paso o desactivar el tutorial

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs:134-187`.

**Evidencia:** la nueva lógica de ocultado (`TutorialTargetIndicator.cs:184-190`) no tiene ninguna aserción. Nadie comprueba `ActiveUIArrow`/`ActiveUIPulseHighlight` después de avanzar a `CookFirstDish` o de poner `isTutorialActive = false`.

**Arreglo sugerido:** extender la prueba del indicador con ambos escenarios.

### P6 (Baja) La aserción de altura del texto es tautológica

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs:129-130`.

**Evidencia:** `LayoutPanel` (`TutorialUI.cs:629-637`) dimensiona el panel como `top + ceil(preferredHeight) + bottom + 2`, por lo que `rect.height >= preferredHeight` se cumple por construcción; solo detectaría un error aritmético interno. No verifica que el panel quepa en pantalla ni que el texto no quede tapado por otros elementos.

**Arreglo sugerido:** asertar que el rect del panel cabe dentro del canvas y que el texto no se solapa con los botones; usar un `CanvasScaler` representativo.

---

## Falsos positivos verificados (no requieren cambio)

- **"El resaltado bloquea clics":** no. Tanto la flecha como el pulso tienen `raycastTarget = false` (`TutorialTargetIndicator.cs:240` y 258) y `LayoutElement.ignoreLayout = true` (236-237 y 255-256). No hay ningún `Graphic` bloqueante nuevo.
- **"Saves viejos sin `phoneShopOrders`":** cubierto. El campo tiene inicializador (`SaveData.cs:324`), `NormalizeCollections` lo recrea si viene null (`SaveData.cs:579`) y `HasDeliveredPhonePurchaseWithStock` lo comprueba (`TutorialManager.cs:170`).
- **"Null de `InventoryManager`":** cubierto contra NRE (`TutorialManager.cs:129-130` y 168-170). Solo queda el hueco de reintento descrito en B3.
- **"El pack inicial cuenta":** con el código actual no puede contar por sí solo: el bucle solo lee `phoneShopOrders` y el pack no crea órdenes. El problema real es el cruce con órdenes antiguas (B1), no el pack aislado.
- **"Órdenes `EnCamino`/`ListoParaRetirar` cuentan":** no, el filtro exige `PhoneOrderStatus.Entregado` (`TutorialManager.cs:176`).
- **"Autocompletado sin ninguna compra real":** imposible: exige una orden `Entregado`, que solo se crea por compra o reclamo. El riesgo es la orden obsoleta (B1).

---

## Notas menores

- El texto del Paso 0 usa el literal "2 minutos" (`TutorialManager.cs:43`) mientras `PhoneShopPricing.DeliverySeconds` es 120 (`PhoneShopModels.cs:61`). Hoy coinciden, pero el literal se desincroniza si cambia la constante.
- El resaltado del teléfono abierto apunta a `Tile_Tienda` sin comprobar la vista actual del teléfono (`TutorialTargetIndicator.cs:193-211`); si el grid de inicio permanece activo bajo otra app, puede señalar un tile fuera de pantalla. No pude verificarlo sin ejecutar Unity; queda como riesgo a inspeccionar, no como bug confirmado.

---

## Pendientes

- Ejecutar en Unity (lo hará Claude): `FixTutorialPaso0EditModeTests`, `Lanz2EditModeTests`, `RevTutorialHoyEditModeTests`, `QaTutorialTactilEditModeTests` y `TutorialTargetIndicatorEditModeTests`.
- Ningún archivo fuera del alcance fue tocado. No se requiere edición adicional en esta tarea.
