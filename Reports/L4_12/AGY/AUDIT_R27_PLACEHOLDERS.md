# AUDIT_R27_PLACEHOLDERS — uGUI Image.sprite null-sprite audit (R27)

**Proyecto:** Villa del Chef  
**Regla:** AGENTS.md §21 — Contrato uGUI de Catálogos y Prevención de Placeholders Blancos [R27]  
**Regla:** Si `sprite == null` → `Image.enabled = false`.  
**Entregable:** Report-only (no se modifica ningún `.cs`).  
**Ruta:** `Reports/L4_12/AGY/AUDIT_R27_PLACEHOLDERS.md` (fuera de `Assets/`)

## Alcance

Se audita `Assets/_Projet/Scripts/UI` en busca de asignaciones `Image.sprite = ...` (o `icon.sprite = ...`) que puedan quedar con `sprite == null` sin deshabilitar `Image.enabled`, lo que produciría cuadrados blancos vacíos (placeholders) en pantalla.

Solo cuentan componentes `uGUI.Image`. Quedan fuera de scope `SpriteRenderer.sprite`.

## Clasificación de riesgo

- **High:** el sprite proviene de `IngredientSO.icon`, `RecipeSO.icon`, un diccionario/catálogo, o `Resources.Load<Sprite>` sin comprobación de null previo, y no hay guarda de `enabled`.
- **Low:** el sprite está casi seguro asignado (asset fijo del proyecto) o ya está protegido con `enabled = sprite != null` / `if (sprite != null)`.

## Hallazgos

| archivo:línea | pantalla | riesgo | arreglo sugerido (una línea) |
|---|---|---|---|
| `Assets/_Projet/Scripts/UI/CookStationUI.cs:1030` | Cocina móvil (vista móvil de estación) | High | Añadir `image.enabled = sprite != null;` tras `image.sprite = sprite;` en el helper `MobileSkin` |

### Detalle del hallazgo (High)

**`CookStationUI.cs` — helper `MobileSkin` (líneas 1028-1032):**

```csharp
private static Image MobileSkin(RectTransform rect, Sprite sprite, bool hit)
{
    var image = rect.gameObject.AddComponent<Image>();
    image.sprite = sprite;          // <-- SIN guarda de enabled
    image.type = Image.Type.Sliced;
    image.raycastTarget = hit;
    if (sprite != null) image.pixelsPerUnitMultiplier = 100f / Mathf.Max(1, sprite.pixelsPerUnit);
    return image;
}
```

`MobileSkin` no establece `image.enabled` cuando `sprite == null`, por lo que cualquier llamada con sprite nulo renderiza un `Image` sin sprite (cuadrado blanco).

El sprite fluye desde `Resources.Load<Sprite>` sin comprobación de null en los llamadores:

- Línea 824: `MobileSkin(mobileRoot, mobilePanelSprite, true)` — `mobilePanelSprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")` (línea 818).
- Línea 826: `MobileButton(..., Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice"))` — carga directa, puede ser null.
- Líneas 831-833: `MobileButton(..., mobileButtonSprite)` — `mobileButtonSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice")` (línea 820).
- Línea 836: `MobileButton(..., mobileSuccessSprite)` — `mobileSuccessSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice")` (línea 821).
- Línea 960: `MobileSkin(tile, i == selectedIndex ? PrimaryButtonSprite() : mobileCardSprite, true)` — `PrimaryButtonSprite()` y `mobileCardSprite` (línea 819) pueden ser null.
- Línea 988: `MobileSkin(rect, mobileCardSprite, true)` — puede ser null.

Además, `MobileButton` (línea 1000-1008) delega internamente en `MobileSkin(rect, sprite, true)`, por lo que todos sus llamadores heredan el mismo riesgo.

**Nota:** El helper hermano `MobileImage` (líneas 1033-1037) YA está protegido con `image.enabled = sprite != null;`, lo que confirma el patrón esperado y hace el caso de `MobileSkin` una omisión localizada.

## Archivos verificados — descartados (no son violaciones)

Todos los siguientes ya protegen `enabled` o guardan el null antes de asignar, por lo que se excluyen del reporte:

| Archivo:líneas | Pantalla | Motivo |
|---|---|---|
| `UI/OrderBoardInitializer.cs:122,226,362,503,559` | Pizarra de comandas | `if (sprite != null)` antes de `.sprite =` |
| `UI/TableOrderNotesUI.cs:499-502` | Comanda de mesa | línea 502 `slip.icon.enabled = slip.icon.sprite != null;` |
| `UI/MarketUI.cs:120-124, 382-383` | Tienda mercado | `Resources.Load` null-checked; `iconImg.enabled = icon != null;` |
| `UI/VendorUI.cs:100-121,150-164,210-212,308-311,610-635,716-719,858-867,1016-1019,1131-1134` | Tienda NPC | null-guardados o `SetActive`/`enabled` |
| `UI/PhoneUIController.cs:1027,2129,3688,3841,3853` | Teléfono | protegidos (`if (phoneChassis != null)`, `ApplyIconSprite` establece `enabled=false`, sprite procedimental o helpers protegidos) |
| `UI/BuildUI.cs:398-400` | Construcción | `iconImg.enabled = icon != null;` |
| `UI/KitchenReferenceLayout.cs:33` | Referencia de cocina | `i.enabled = sprite != null;` |
| `UI/KitchenStationView.cs:288` | Vista de estación | `dishIcon.enabled = dishIcon.sprite != null;` |
| `UI/QuestUI.cs:334-335` | Misiones | `iconImg.enabled = icon != null;` (comentario R27) |
| `UI/PhoneMessageUI.cs:860-868` | Mensajes del teléfono | `ApplySprite` establece `img.enabled = sprite != null \|\| !disableIfMissing` |

## Veredict

Se encontró **1 verdadero positivo de riesgo High**: `CookStationUI.cs:1030` (`MobileSkin`). La corrección consiste en añadir una sola línea (`image.enabled = sprite != null;`) dentro de `MobileSkin`, lo que cubre todos sus llamadores (incluidos los de `MobileButton`).

No se modificó ningún archivo `.cs` (audit report-only).
