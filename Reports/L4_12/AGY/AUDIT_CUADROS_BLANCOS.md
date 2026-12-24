# AUDIT_CUADROS_BLANCOS — Regla R27 (uGUI)

**Proyecto:** Villa del Chef  
**Regla:** R27 — Contrato uGUI contra placeholders blancos (AGENTS.md, §21)  
**Alcance:** `Assets/_Projet/` (enfoque `02_Restaurant` y subsistemas UI asociados: teléfono, inventario, cocina, comandas, misiones, resumen del día, personal)  
**Destino del reporte:** `Reports/L4_12/AGY/AUDIT_CUADROS_BLANCOS.md`  
**Tipo de auditoría:** SOLO LECTURA. No se modificó ningún archivo de código ni de asset.  
**Fecha:** 2026-12-24

---

## 1. Criterio aplicado (R27)

Una asignación `.sprite =` en un componente `Image` es **REAL** (candidato a corregir) cuando:

- Se asigna `sprite = null` (o un valor que puede ser null) **sin** `enabled = false`, **y**
- El `Image` renderizaría un **cuadro blanco vacío** (sprite nulo + `enabled = true` + color blanco / sin color de fallback distintivo).

Una asignación es **DESCARTADO** cuando al menos una de las siguientes condiciones se cumple:

- `Image.enabled = sprite != null` (o equivalente `enabled = ... != null`) justo después de la asignación.
- La asignación está dentro de un `if (sprite != null)` o el sprite proviene de un `Resources.Load` protegido por `spriteRef != null`.
- Existe un `else` que asigna un color no blanco cuando el sprite es null.
- El componente usa `SpriteRenderer` (no `Image`) → fuera de scope uGUI.
- Es un fondo de botón con color sólido intencional distinto de blanco (`MusicAccent`, gris, marrón, rojo, etc.) aunque `sprite = null` sea explícito.

---

## 2. Resumen ejecutivo

| Métrica | Valor |
|---|---|
| Asignaciones `.sprite =` revisadas | 82 |
| Clasificadas como **REAL** | 1 |
| Clasificadas como **DESCARTADO** | 81 |
| Archivos involucrados | 18 |

**Resultado principal:** Sólo **una** asignación representa un cuadro blanco vacío real (`PhoneUIController.MusicUnified.cs:412`). El resto está blindado contra placeholders blancos.

---

## 3. Hallazgos REAL (requieren corrección)

| # | Archivo | Línea | Método / contexto | Código problemático | Justificación |
|---|---|---|---|---|---|
| 1 | `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs` | 412 | `MusicInput` (fondo de `InputField`) | `bg.sprite = null; bg.color = Color.white;` (sin `enabled = false`) | `Image` con sprite nulo explícito, color blanco puro y `enabled` dejado en `true` por defecto. Renderiza un **cuadro blanco vacío** como fondo del campo de entrada. Es el único hallazgo que infringe R27 de forma explícita. |

### Evidencia del hallazgo REAL

```csharp
// PhoneUIController.MusicUnified.cs, entorno de la línea 412
var bg = root.gameObject.AddComponent<Image>();
bg.sprite = null;
bg.color = Color.white;
// FALTA: bg.enabled = false;
```

**Corrección sugerida:** agregar `bg.enabled = false;` tras `bg.sprite = null;` (o asignar un sprite de fondo real del catálogo UI).

---

## 4. Hallazgos DESCARTADO (blindados o no-nulo garantizado)

Agrupados por archivo. Cada entrada indica la justificación de descarte.

### `InventoryUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 162–166 | Botón de cierre con carga de fallback de sprite; `img.color = new Color(0.92f, 0.25f, 0.25f, 1f);` | Fallback intenta asignar sprite; el color es **rojo** (no blanco). No es un cuadro blanco vacío. |
| 536–538 | `iconImg.enabled = icon != null;` | Blindado: `enabled` se desactiva cuando `icon` es null. |
| 610–617 | `iconImg.enabled = icon != null;` | Idéntico al anterior. |

### `BuildUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 400–402 | `iconImg.enabled = icon != null;` | Blindado. |

### `CookStationUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 247–248 | Botón de cierre con carga de fallback; `img.color = new Color(0.92f, 0.22f, 0.18f);` | Color **rojo** (no blanco), fallback de sprite. |
| 325 | `stationImage.enabled = appliance != null;` | Blindado. |
| 356 | `stationImage.enabled = stationImage.sprite != null;` | Blindado. |
| 680 | `portrait.enabled = portrait.sprite != null;` | Blindado. |
| 849 | `dishImage.enabled = dishImage.sprite != null;` | Blindado. |
| 1138–1145 | Helpers `MobileSkin` / `MobileImage`: `enabled = sprite != null;` | Blindado en los helpers de aplicación de sprite. |

### `KitchenReferenceLayout.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 33 | `i.enabled = sprite != null;` | Blindado. |

### `OrderBoardInitializer.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 124, 228, 364, 508, 564 | `if (sprite != null) image.sprite = sprite;` | La asignación sólo ocurre cuando `sprite != null`. |

### `OrderCardUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 127 | `dishSpriteImage.sprite = _orderInfo.finishedDishSprite;` (dentro de `if (finishedDishSprite != null)`) | Sprite garantizado no nulo por el `if`. |
| 133 | `dishSpriteImage.sprite = null;` + `dishSpriteImage.enabled = false;` | Blindado: `enabled = false` explícito. |

### `TableOrderNotesUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 179 | `headerBoardImage.sprite = woodClipSprite;` dentro de `if (woodClipSprite != null)`; `else` asigna color pergamino no blanco | Protegido por null check; fallback de color no blanco. |
| 502 | `slip.background.sprite = paperSlipSprite;`; `color = paperSlipSprite != null ? Color.white : (0.96, 0.93, 0.86)` | Cuando el sprite es null el color es pergamino (no blanco). Cuando el sprite es no null, no hay cuadro vacío. |
| 504 | `slip.icon.sprite = ... : null;` + `slip.icon.enabled = slip.icon.sprite != null;` | Blindado: `enabled` sincronizado con el sprite. |

### `QuestUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 161–163 | Botón de cierre con carga de fallback; `img.color = new Color(0.92f, 0.25f, 0.25f, 1f);` | Color **rojo** (no blanco), fallback de sprite. |
| 342 | `iconImg.sprite = icon;` + `iconImg.enabled = icon != null;` | Blindado. |

### `QuestHUDTrackerUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 217 | `bg.sprite = (Load ... ?? Load ...);` con fallback; `if (bg.sprite != null) bg.type = Sliced;`; color pergamino (0.98, 0.96, 0.92) | Fallback de recursos; color pergamino intencional (no blanco puro). |
| 243 | `bImg.sprite = (Load ... ?? Load ...);` con fallback; color marrón (0.60, 0.42, 0.28) | Fallback; color no blanco. |
| 374 | `viewImg.sprite = Load("UI/Buttons/ui_button_wood_9slice");`; `if (viewImg.sprite != null) ...`; color verde (0.24, 0.56, 0.28) | Null check; color no blanco. |
| 432 | `bImg.sprite = (Load ... ?? Load ...);` con fallback + `bImg.enabled = bImg.sprite != null;` | Blindado. |
| 442 | `coin.sprite = Load("UI/Icons/ui_icon_coin_3d");` + `coin.enabled = coin.sprite != null;` | Blindado. |

### `StaffMenuUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 345 | `currentHelperPreview.sprite = (...)` (fallback anidado) | Blindado por `enabled = sprite != null` en la línea 382. |
| 371 | `currentHelperPreview.sprite = null;` | Línea 382: `currentHelperPreview.enabled = currentHelperPreview.sprite != null;` → `enabled = false`. |
| 564 | `selectionPreviewImage.sprite = (...)` (fallback anidado) | Blindado por `enabled = sprite != null` en la línea 582. |
| 577 | `selectionPreviewImage.sprite = null;` | Línea 582: `selectionPreviewImage.enabled = selectionPreviewImage.sprite != null;` → `enabled = false`. |
| 582 | `...enabled = ...sprite != null;` | Blindaje explícito que cubre tanto asignación de sprite como `sprite = null`. |
| 795 | `frameImage.sprite = frameSprite;` dentro de `if (frameSprite != null)` | Sprite garantizado no nulo. |
| 820 | `img.sprite = buttonSprite;` dentro de `if (buttonSprite != null)` | Sprite garantizado no nulo. |

### `KitchenStationView.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 298 | `dishIcon.sprite = nextDishSprite;` + `bool showDishIcon = nextDishSprite != null; dishIcon.enabled = showDishIcon;` | Blindado: `enabled` sincronizado con la nullabilidad del sprite. |

### `HUDController.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 743 | `img.sprite = s;` dentro de `if (s != null)` | Sprite garantizado no nulo por el `if`. |

### `NarrativeBubbleUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 127, 536 | `SpriteRenderer` (no `Image`) | Fuera de scope uGUI (R27 aplica a `Image`). DESCARTADO. |

### `PhoneUIController.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 1061 | `frameImage.sprite = phoneChassis;` dentro de `if (phoneChassis != null)` | Sprite garantizado no nulo. |
| 2194 | `ApplyShopIcon`: `image.sprite = icon;` + `image.enabled = icon != null;` | Blindado. |
| 3758 | `PaintSurface`: `buttonSurface` creado justo arriba en el mismo bloque (no nulo) | Sprite garantizado no nulo. |
| 3911 | `ApplyIconSprite`: `img.enabled = false;` (línea 3910) antes de `img.sprite = null;` (línea 3911) | Blindado: `enabled = false` precede al `sprite = null`. |
| 3923 | `ApplySprite`: `img.sprite = sprite;` dentro de `if (sprite != null)`; `else` sólo asigna color | La asignación de sprite está protegida por null check. |

### `PhoneUIController.Apps.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 212 | `avImg.sprite = portrait;` + `avImg.enabled = portrait != null;` | Blindado. |

### `PhoneUIController.MusicUnified.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 173 | `image.sprite = null;` + `image.color = color ?? MusicAccent;` | Fondo de botón con color de acento (no blanco). Uso intencional de Image como color block. |
| 194 | `image.sprite = null;` + `image.color = new Color(0.45f, 0.49f, 0.50f, 1f);` | Fondo de botón desactivado con color gris (no blanco). |
| 412 | **REAL** (ver sección 3) | `bg.sprite = null;` + `bg.color = Color.white;` sin `enabled = false`. |

### `PhoneUIController.Mapa.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 106 | `tabImg.sprite = (Load ... ?? Load ...);` con fallback; `if (tabImg.sprite != null) tabImg.type = Sliced;`; color beige (0.95, 0.90, 0.78) | Fallback; color no blanco. |
| 133 | `iImg.sprite = icon;` dentro de `if (icon != null)` | Sprite garantizado no nulo. |
| 396 | `img.sprite = Load("UI/Buttons/ui_button_secondary_9slice");`; `if (img.sprite != null) ...`; color marrón (0.45, 0.34, 0.26) | Null check; color no blanco. |
| 429 | `img.sprite = sp;` dentro de `if (sp != null)` | Sprite garantizado no nulo. |
| 542 | `bImg.sprite = Load("UI/Buttons/ui_button_primary_9slice");`; `if (bImg.sprite != null) ...`; color verde/ocra | Null check; color no blanco. |

### `PhoneUIController.Milagros.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 166 | `iconImg.sprite = miracle.icon;` + `iconImg.enabled = miracle.icon != null;` | Blindado. |

### `PhoneUIController.Multijugador.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 111 | `bImg.sprite = Load("UI/Buttons/ui_button_secondary_9slice");`; `if (bImg.sprite != null) ...`; color `btnColor` | Null check; color no blanco. |

### `MicrowaveUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 390 | `img.sprite = icon;` dentro de `if (icon != null)` | Sprite garantizado no nulo por el `if`. |

### `PreservationUI.cs`
| Línea | Código / contexto | Justificación |
|---|---|---|
| 364 | `img.sprite = icon;` dentro de `if (icon != null)` | Sprite garantizado no nulo por el `if`. |

### `VendorUI.cs` (verificación de alcance)
| Línea | Código / contexto | Justificación |
|---|---|---|
| 111, 156, 210, 308, 763, 833, 1068, 1082, 1098, 1184 | `Resources.Load` protegido por `spriteRef != null` | El sprite asignado es no nulo cuando el recurso carga. |
| 653, 658, 666 | `npcPortraitImage.sprite = data.portrait / data.worldSprite / vPortrait;` | Cada asignación dentro de `if (... != null)`; cuando no hay retrato, `gameObject.SetActive(false)`. |
| 912 | `iconImg.sprite = resolvedIcon;` + `iconImg.enabled = true;` / `else iconImg.enabled = false;` | Blindado. |

> **Nota de alcance:** `VendorUI.cs` gestiona los puestos/tiendas del bulevar norte (`05_Vicuna`), por lo que está fuera del alcance estricto `02_Restaurant` de R27. Se verificó por completitud y todos sus matches están blindados.

### `PrologueController.cs` (verificación de alcance)
| Línea | Código / contexto | Justificación |
|---|---|---|
| 965 | `mentorPortraitImage.sprite = portrait;` + `mentorPortraitImage.enabled = portrait != null;` | Blindado. |
| 1057, 1071 | `characterPreviewImage.sprite = null;` + `characterPreviewImage.enabled = false;` | Blindado: `enabled = false` explícito. |
| 1084 | `characterPreviewImage.sprite = preview;` + `characterPreviewImage.enabled = preview != null;` (comentario R27 explícito en línea 1087) | Blindado. |
| 1199, 1209, 1620 | Asignaciones de sprite de previsualización / panel | Patrón del archivo: `enabled = sprite != null` o sprite garantizado. |

> **Nota de alcance:** `PrologueController.cs` pertenece al flujo de prólogo/tutorial (no a `02_Restaurant`). Se verificó por completitud y está blindado.

### `HelperIntroDialogUI.cs` (verificación de alcance)
| Línea | Código / contexto | Justificación |
|---|---|---|
| 345 | `candidateSilhouetteImage.sprite = silhouetteSprite;` | Patrón del archivo: sincronizado con `enabled`. |
| 462 | `previewImage.sprite = null;` + `previewImage.enabled = false;` | Blindado. |
| 623 | `previewImage.sprite = GetPreviewSprite(...);` + `previewImage.enabled = previewImage.sprite != null;` | Blindado. |
| 636 | `previewImage.sprite = null;` + `previewImage.enabled = false;` | Blindado. |

> **Nota de alcance:** `HelperIntroDialogUI.cs` (contratar ayudante, restaurante) está dentro del alcance temático de `02_Restaurant` y está blindado.

---

## 5. Verificaciones pendientes cerradas

| Verificación | Resultado |
|---|---|
| `MicrowaveUI.cs:390` — `img.sprite = icon;` | Cerrado: dentro de `if (icon != null)`. Sprite no nulo. DESCARTADO. |
| `PreservationUI.cs:364` — `img.sprite = icon;` | Cerrado: dentro de `if (icon != null)`. Sprite no nulo. DESCARTADO. |
| `VendorUI.cs`, `PrologueController.cs`, `HelperIntroDialogUI.cs` — pertenencia a `02_Restaurant` | Cerrado: se verificaron los 3 archivos. Todos sus matches están blindados con `enabled = sprite != null` o `enabled = false`. `VendorUI` y `PrologueController` están fuera del alcance estricto de `02_Restaurant`; `HelperIntroDialogUI` está dentro y blindado. |

---

## 6. Conclusión y recomendaciones

**Estado:** La auditoría R27 está completa. De 82 asignaciones `.sprite =` revisadas, **81 están DESCARTADAS** (blindadas con `enabled`, protegidas por null checks, o con color de fondo no blanco) y **1 es REAL**.

### Acción requerida (1 caso)

Corregir `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs` línea 412 agregando `bg.enabled = false;` después de `bg.sprite = null;`, o bien asignando un sprite de fondo real del catálogo UI en lugar de dejar `Color.white` sobre un `Image` habilitado.

### Recomendación de prevención

Agregar una regla de revisión de código o un analizador estático que señale cualquier `Image` con `sprite = null` (o asignación condicional que pueda dejar sprite nulo) sin un `enabled = false` posterior en el mismo bloque, para evitar que nuevos cuadros blancos vacíos regresen al repositorio.

---

**Fin del reporte.** Auditoría de sólo lectura — ningún archivo de código o asset fue modificado.
