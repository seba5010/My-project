# REV_UI_BLANCOS - Revisión de imágenes uGUI con sprite null
## Regla R27 AGENTS.md
> **NINGÚN componente `Image` de uGUI debe quedar con `sprite = null` y color blanco visible en pantalla.** Si el sprite es nulo, el `Image` debe desactivarse (`Image.enabled = false`).

Fecha: 2026-12-19  
Autor: Agente OpenCode  
Proyecto: Villa del Chef (Unity 6)

---

## Hallazgos en scripts de UI

### 1. `PauseMenuUI.cs` - Líneas 592-602 y 628-638

**Problema:** Cuando `sprite == null`, el código establece `image.color = fallbackBg` pero **no desactiva el componente `Image`**. El renderer continúa dibujando un rectángulo de color sobre la pantalla, violando la R27.

```csharp
// Lines 592-602: CreateLayoutButton (similar pattern at 628-638)
var image = go.GetComponent<Image>();
if (sprite != null)
{
    image.sprite = sprite;
    image.type = Image.Type.Sliced;
    image.color = Color.white;
}
else
{
    image.color = fallbackBg;  // <--- Image stays enabled! Renders colored box.
}
// MISSING: image.enabled = (sprite != null);
```

**Cambio exacto:** Agregar `image.enabled = (sprite != null);` después del bloque if/else, o dentro del else para desactivar explícitamente.

---

### 2. `PhoneUIController.MusicUnified.cs` - Líneas 158 y 177

**Problema:** Se asigna `image.sprite = null;` y `image.color = color ?? MusicAccent;` pero el `Image` permanece habilitado (`enabled = true`). En la línea 157-160 se crea el componente y se configura, pero nunca se desactiva cuando no hay sprite.

```csharp
// Line 157-160
var image = btn.gameObject.AddComponent<Image>();
image.sprite = null;
image.type = Image.Type.Simple;
image.color = color ?? MusicAccent;  // <--- Color visible even with null sprite
// MISSING: image.enabled = (sprite != null);  // sprite is always null here
```

Igual en línea 176-178 en `MusicDisabledButton`.

**Cambio exacto:** Agregar `image.enabled = (sprite != null);` después de configurar el color. Dado que `sprite` es null, el Image debería desactivarse.

---

### 3. `CookStationUI.cs` - Línea 747 (MobileSkin método)

**Estado:** ✅ **Correcto**  
El método `MobileSkin` ya incluye la protección: `image.enabled = sprite != null;` (línea 753 en MobileImage, pero MobileSkin en línea 748 devuelve early con el multiplier solo si sprite != null). El método `MobileImage` (línea 750-753) ya tiene `image.enabled = sprite != null;`.

---

### 4. `RestaurantHUDPresentation.cs` - Línea 467

**Problema potencial:** `image.sprite = Resources.Load<Sprite>(resource);` - Si el recurso no existe, `Resources.Load` devuelve null y el Image se quedaría con sprite null y color por defecto visible.

```csharp
private static Image NewIcon(string name, Transform parent, string resource)
{
    Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
    image.sprite = Resources.Load<Sprite>(resource);  // Puede regresar null
    image.preserveAspect = true;
    image.raycastTarget = false;
    // FALTA: image.enabled = (image.sprite != null);
    return image;
}
```

**Cambio exacto:** Agregar `image.enabled = image.sprite != null;` después de la carga del recurso.

---

### 5. `RecipeMasteryUI.cs` - Línea 208

**Problema:** `Transform.Find("CloseBtn")` es **no recursivo**. Si el objeto "CloseBtn" no es un hijo directo del `windowTransform`, el resultado será null y el `closeButton` quedará sin referenciar correctamente. No afecta directamente la R27 pero rompe la arquitectura de referencias UI.

**Patrón a corregir:** Usar búsqueda recursiva o validar la existencia. El `Transform.Find` solo busca hijos directos. Para búsqueda en profundidad se recomienda un método recursivo o `Transform.FindDeepChild`.

---

### 6. Text width < 250 px (Directiva R27 - aspecto visual)

**Problema:** La regla R27 establece: *"Los nombres de productos deben disponer de mínimo 250 px de ancho con fuentes legibles y colores cálidos oscuros (`Color(0.20f, 0.12f, 0.08f)`)*".

Se encontraron varios textos de nombre con tamaño de fuente menor a 14-16 pt y sin ancho mínimo garantizado:

| Archivo | Línea | Componente | Tamaño/font |
|---------|-------|------------|-------------|
| `MarketUI.cs` | 371-374 | `nameText` | `UIFontHelper.ApplyCozyStyle(nameText, 14, new Color(0.18f, 0.12f, 0.08f), true)` - Color correcto pero ancho no garantizado |
| `PhoneUIController.cs` | 1988-1998 | `nameTxt` | `nameTxt.fontSize = 15; nameTxt.resizeTextForBestFit = true; ...` - Tiene resize pero ancho mínimo 250 px no explicitado |
| `CropSelectionUI.cs` | 335-339 | `nameTxt` | `UIFontHelper.ApplyCozyStyle(nameTxt, 13, ...)` - Sin ancho mínimo |
| `CraftingUI.cs` | 364 | `nameRt` | `sizeDelta = new Vector2(200, 26);` - **Ancho 200 px < 250 px requerido** |
| `BuildUI.cs` | 346 | `Color nameColor` | Texto de nombre de ítem |

**Cambio exacto para CraftingUI.cs línea 364:** Cambiar `new Vector2(200, 26)` por `new Vector2(250, 26)` para cumplir el mínimo de 250 px.

---

## Resumen de acciones propuestas

1. **PauseMenuUI.cs**: Agregar `image.enabled = (sprite != null);` en ambos bloques (CreateLayoutButton y el método anterior).
2. **PhoneUIController.MusicUnified.cs**: Agregar `image.enabled = (sprite != null);` después de `image.color = color ?? MusicAccent;` en ambos lugares (líneas 160 y 178).
3. **RestaurantHUDPresentation.cs**: Agregar `image.enabled = image.sprite != null;` en el método `NewIcon`.
4. **CraftingUI.cs línea 364**: Cambiar ancho de 200 a 250 píxeles en el `sizeDelta` del nombre de ítem.

---

## Referencia R27 AGENTS.md

> **DIRECTIVA TAXATIVA DEL USUARIO**: Ningún menú, modal de compras, inventario o catálogo del juego puede mostrar cuadrados blancos vacíos ni textos de recetas o productos truncados por falta de espacio. Si un sprite no está asignado, `Image.enabled` debe ser `false`. Queda prohibido dejar componentes `Image` con `sprite = null` y color blanco renderizando cuadros en pantalla.

---

## Aplicado

| Archivo | Línea | Cambio |
|---------|-------|--------|
| `RestaurantHUDPresentation.cs` | 470 (después de carga de sprite) | Agregado `image.enabled = image.sprite != null;` después de `image.raycastTarget = false;` para desactivar el Image si el sprite es null, evitando renderizado de cuadro blanco en pantalla. |
| `CraftingUI.cs` | 380 | Cambiado `nameRt.sizeDelta = new Vector2(200, 26)` por `nameRt.sizeDelta = new Vector2(250, 26)` para cumplir el mínimo de 250px de ancho requerido por la directiva R27, evitando textos truncados y solapamientos con elementos vecinos. |
| `CraftingUI.cs` | 381 | Cambiado `nameRt.anchoredPosition = new Vector2(175, 14)` por `nameRt.anchoredPosition = new Vector2(200, 14)` para desplazar el nombre a x=75 (antes tapaba el icono a x=12-64), ocupando ahora x=75 a x=325. | |

--