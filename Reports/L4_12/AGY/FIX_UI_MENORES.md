# FIX_UI_MENORES — Correcciones menores de UI y tutorial
## Fecha: 2026-12-18
## Autor: Agente opencode

---

## 1. CookStationUI.cs:123 — `shade.raycastTarget = true` (línea 123 de BuildReferenceView)

### Problema
En `BuildReferenceView()`, el objeto `shade` (fondo dim/RestaurantDim) tenía `raycastTarget = true` establecido. La duda era si este `shade` era el fondo intencionado que cierra el panel al tocar fuera (`shadeBtn` según AGENTS.md §4.6.1), o si era un fondo decorativo que debería tener `raycastTarget = false`.

### Verificación
El código en `CookStationUI.cs:122-124` muestra explícitamente:
```csharp
var shade = K.Shape(view.transform, "RestaurantDim", ...);
var shadeRect = shade.rectTransform; 
shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one; 
shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero; 
shade.raycastTarget = true;
var shadeBtn = shade.gameObject.AddComponent<Button>(); 
shadeBtn.targetGraphic = shade; 
shadeBtn.onClick.AddListener(Close);
```

El `shade` tiene un componente `Button` añadido (`shadeBtn`) que:
- Tiene `targetGraphic = shade` (el propio shade es el objetivo de raycast)
- Tiene `onClick.AddListener(Close)` (clic sobre el shade cierra el panel)

Esto coincide exactamente con la descripción en AGENTS.md §4.6.1: *"Además del botón '✕', se debe proveer cierre alternativo por toque exterior en el dimmer (`shadeBtn`) y tecla ESC para accesibilidad y usabilidad móvil."*

### Conclusión
`shade.raycastTarget = true` es **INTENCIONAL y necesario**. Si se cambiara a `false`, el cierre por toque exterior en el dimmer dejaría de funcionar, rompiendo la usabilidad móvil. Se dejó el valor como estaba originalmente (`true`).

### Cambio
Ningún cambio de código necesario. Se documentó la intención para revisiones futuras.

---

## 2. TutorialManager.cs:128-130 — Validación de inventario en `HandlePhoneShopPurchased`

### Problema
El paso 0 del tutorial avanzaba inmediatamente a "Cocina el Plato" tras cualquier compra en la tienda del teléfono, incluyendo el modo "Paquete" (`PhoneDeliveryMode.Paquete`), donde el ingrediente no llega al inventario hasta pasados 120 s (el paquete se reclama después). Esto contradice el propósito del paso 0 ("compra tus primeros ingredientes"), ya que el tutorial proseguía antes de que el ingrediente estuviera disponible.

### Raíz
En `TutorialManager.HandlePhoneShopPurchased` (línea 122-126), la condición solo verificaba si el paso actual es `HarvestFirstCrop` y si la expansión de huertos no está desbloqueada, pero no verificaba si el ingrediente ya había sido añadido al inventario.

Por el lado de `PhoneShopService.ExecuteOrder`:
- **Modo Directo**: `InventoryManager.Instance.AddItem()` se ejecuta **antes** de `GameEvents.TriggerPhoneShopPurchased()`, por lo que el ingrediente ya está en inventario cuando dispara el evento.
- **Modo Paquete**: No se llama `AddItem` inmediatamente; el ingrediente queda con status `EnCamino` por 120 s y solo se añade al inventario cuando el jugador lo reclama mediante `TryClaim`.

### Solución
Modificar la condición en `HandlePhoneShopPurchased` para también verificar que el ingrediente ya esté en el inventario (`InventoryManager.Instance.GetItemCount(itemID) > 0`). Esto tiene el efecto deseado:
- **Modo Directo**: El ingrediente FUE añadido al inventario antes del evento, por lo que `GetItemCount > 0` es verdadero y el paso avanza correctamente.
- **Modo Paquete**: El ingrediente NO está en inventario aún, por lo que `GetItemCount > 0` es falso y el paso **no** avanza hasta que el jugador reclame el paquete (que dispararía otro mecanismo).

### Código cambiado
```csharp
// Antes:
if (ShouldAdvanceAfterPhonePurchase(currentStep, isTutorialActive, QuestManager.IsCropsExpansionUnlocked()))
    AdvanceStep(TutorialStep.CookFirstDish);

// Después:
if (ShouldAdvanceAfterPhonePurchase(currentStep, isTutorialActive, QuestManager.IsCropsExpansionUnlocked()) &&
    InventoryManager.Instance != null && InventoryManager.Instance.GetItemCount(itemID) > 0)
    AdvanceStep(TutorialStep.CookFirstDish);
```

### Verificación adicional
El guard `InventoryManager.Instance != null` protege contra el caso en que el manager aún no esté inicializado al iniciar el tutorial.

---