# AUDIT_BOTONES_TACTILES

**Objetivo:** Auditar botones y zonas táctiles creados por código en `Assets/_Projet/Scripts/UI` y `Assets/_Projet/Scripts/Phone` para Android móvil.
**Regla aplicada:** objetivo táctil mínimo ~44–48 px (alto/ancho) a resolución de referencia del CanvasScaler (1920×1080 dominante). Textos de menú/estado/misión mínimo 14 pt (regla R28).
**Entregable:** solo este reporte (report-only, no se editan C#/escenas/assets).
**Ruta del reporte:** `Reports/L4_12/AGY/AUDIT_BOTONES_TACTILES.md` (raíz del proyecto, fuera de `Assets/`).

---

## 1. Contexto y reglas

- CanvasScaler referencia dominante: **1920×1080** (`PhoneUIController.cs:1059-1062`, `UIFontHelper.cs:343-344`). También 1280×720 (`WorkerSupplyMonitor.cs:211`) y 1350×727 (`RecipeExperimentUI.cs:77`).
- Umbral táctil: **< 44 px** = problema (alto y/o ancho). 44–47 px = límite/borderline. ≥ 48 px = aceptable.
- Fuente mínima móvil (R28): **14 pt** (recomendado 14–16 pt, alto contraste).
- Prioridad: elementos de uso frecuente (cerrar paneles, botones de acción principales, pestañas del teléfono, botones de cocina/comandas).

---

## 2. Botones de cierre (× / CloseBtn) — prioridad ALTA

| # | Archivo:línea | Tamaño actual | Pantalla | Estado | Tamaño sugerido |
|---|---------------|---------------|----------|--------|-----------------|
| 1 | `AlbumUI.cs:998` | 42×42 px | Álbum (fotos/recetas) | ❌ < 44 | 48×48 px |
| 2 | `CookStationUI.cs:109` | 46×46 px | Cocina (estación) | ⚠️ borderline | 48×48 px |
| 3 | `CookStationUI.cs:227` | 46×46 px | Cocina (estación) | ⚠️ borderline | 48×48 px |
| 4 | `CraftingUI.cs:176` | 46×46 px | Taller/Crafting | ⚠️ borderline | 48×48 px |
| 5 | `DaySummaryUI.cs:296` | 44×44 px | Resumen del día | ⚠️ umbral | 48×48 px |
| 6 | `ExpansionUI.cs:67` | 46×46 px | Expansión | ⚠️ borderline | 48×48 px |
| 7 | `OrderBoardInitializer.cs:215-220` | 44×44 px | Comandas/Order board | ⚠️ umbral | 48×48 px |
| 8 | `CropSelectionUI.cs:126` | 44×44 px | Huerta/Cultivos | ⚠️ umbral | 48×48 px |
| 9 | `VendorUI.cs:149` | 50×50 px | Tienda/Vendedor | ✅ OK | — (mantener) |

**Observaciones:**
- `AlbumUI.cs:998` es el único close button claramente por debajo de 44 px (42×42). Es de alta prioridad porque el álbum se abre y cierra con frecuencia.
- Los de 46 px están en el límite; se recomienda normalizar a 48×48 px para coherencia y margen táctil en móvil.
- `VendorUI.cs:149` (50×50) cumple el umbral; no requiere cambio.

---

## 3. Otros botones / zonas táctiles pequeñas

| # | Archivo:línea | Tamaño actual | Pantalla | Estado | Tamaño sugerido |
|---|---------------|---------------|----------|--------|-----------------|
| 10 | `KitchenStationView.cs:94` | 32×32 px (× cancel) | Cocina/Preparación | ❌ muy pequeño | ≥ 44×44 px |
| 11 | `PhoneUIController.cs:922` | 26×26 px (badge) | Teléfono | ❌ muy pequeño | ≥ 40×40 px (o eliminar como botón táctil) |
| 12 | `CropSelectionUI.cs:382` | 136×32 px (alto 32) | Huerta/Cultivos | ❌ alto < 44 | ≥ 44 px de alto |
| 13 | `CraftingUI.cs:435` | 85×42 px (alto 42) | Taller/Crafting | ❌ alto < 44 | ≥ 44 px de alto |
| 14 | `PhoneUIController.cs:895` | 40×40 px (ícono pestaña) | Teléfono | ⚠️ < 44 | 48×48 px |
| 15 | `KitchenEquipmentView.cs:23` | 48×40 px (alto 40) | Cocina equipamiento | ⚠️ alto < 44 | ≥ 44 px de alto |
| 16 | `AlbumUI.cs:799` | minHeight 32 (LayoutElement) | Álbum | ❌ minHeight < 44 | ≥ 44 px |

**Observaciones:**
- `KitchenStationView.cs:94` (botón "CancelPreparation" ×, 32×32) es una de las zonas táctiles más pequeñas y se usa en cocina (alto contacto). Prioridad alta.
- `PhoneUIController.cs:922` (bRt, 26×26, badge de notificación del teléfono) es el elemento táctil más pequeño detectado. No debería ser un botón presionable de 26 px; sugerir agrandar o quitar interacción directa.
- `CropSelectionUI.cs:382` (botón "PlantButton", 136×32) y `CraftingUI.cs:435` (85×42) tienen ancho suficiente pero alto por debajo de 44 px.

---

## 4. LayoutElement minHeight < 44 (candidatos a revisar)

| # | Archivo:línea | Valor | Pantalla | Estado | Nota |
|---|---------------|-------|----------|--------|------|
| 17 | `AlbumUI.cs:799` | minHeight = 32 | Álbum | ❌ | Botón con altura forzada 32 px |
| 18 | `OrderBoardInitializer.cs:324-325` | footer 36 | Comandas | ⚠️ | Posiblemente no es un touch target (verificar) |

**Nota:** `OrderBoardInitializer.cs:324-325` puede ser un contenedor de pie de página y no un botón táctil directo; se marca como pendiente de verificación para evitar falso positivo.

---

## 5. Textos con fontSize < 14 pt — regla R28 (violación)

| # | Archivo:línea | Tamaño actual | Pantalla | Estado | Tamaño sugerido |
|---|---------------|---------------|----------|--------|-----------------|
| 19 | `MicrowaveUI.cs:418` | 11 pt | Microondas/Cocina | ❌ | ≥ 14 pt |
| 20 | `MicrowaveUI.cs:451` | 12 pt | Microondas/Cocina | ❌ | ≥ 14 pt |
| 21 | `MicrowaveUI.cs:471` | 13 pt | Microondas/Cocina | ❌ | ≥ 14 pt |
| 22 | `MicrowaveUI.cs:535` | 11 pt | Microondas/Cocina | ❌ | ≥ 14 pt |
| 23 | `MicrowaveUI.cs:648` | 12 pt | Microondas/Cocina | ❌ | ≥ 14 pt |
| 24 | `PreservationUI.cs:392` | 11 pt | Conservas | ❌ | ≥ 14 pt |
| 25 | `PreservationUI.cs:419` | 12 pt | Conservas | ❌ | ≥ 14 pt |
| 26 | `PreservationUI.cs:487` | 12 pt | Conservas | ❌ | ≥ 14 pt |
| 27 | `PreservationUI.cs:578` | 11 pt | Conservas | ❌ | ≥ 14 pt |

**Observaciones:**
- Todos los textos `< 14 pt` detectados están en `MicrowaveUI` y `PreservationUI` (ambos pantallas de cocina/procesamiento). Son de lectura frecuente durante el juego.
- `CookStationUI.cs:966` usa `Mathf.Max(14,size)` → mínimo 14 pt, cumple R28 (no se reporta).
- `OrderBoardInitializer.cs` tiene varios textos en 14 pt → en el umbral mínimo, aceptable (no se reporta como violación).
- No se encontraron fontSize < 14 en la carpeta `Phone`.

---

## 6. Posibles falsos positivos (no son touch targets o no requieren cambio)

| # | Archivo:línea | Tamaño | Motivo |
|---|---------------|--------|--------|
| FP-1 | `VendorUI.cs:1043` | ifRt 58×58 | Marco de icono, no botón táctil |
| FP-2 | `VendorUI.cs:1086` | nameRt 400×28 | Texto de nombre |
| FP-3 | `VendorUI.cs:1101` | stockRt 400×22 | Texto de stock |
| FP-4 | `VendorUI.cs:1115` | priceRt 130×30 | Texto de precio |
| FP-5 | `VendorUI.cs:1008 / 1146` | btnTxtObj = btnRt.sizeDelta | Texto que copia el tamaño del botón padre |
| FP-6 | `PhoneUIController.cs:904` | tabTxtRt 120×44 | Texto de pestaña |
| FP-7 | `PhoneUIController.cs:948` | notch 120×22 | Elemento visual de muesca, no botón |
| FP-8 | `PhoneUIController.cs:1007` | toast -32×76 | Contenedor de toast (ancho negativo = ajuste automático) |
| FP-9 | `PhoneUIController.cs:1098` | statusBar 0×32 | Barra de estado (ancho 0 = estirar) |
| FP-10 | `PhoneUIController.cs:2153` | sBadge 96×24 | Insignia pequeña (no botón principal) |
| FP-11 | `PhoneUIController.cs:2165` | fBadge 28×20 | Insignia pequeña (no botón principal) |
| FP-12 | `PhoneUIController.cs:2176` | irt 50×50 | Avatar/icono, cumple umbral |

---

## 7. Resumen por pantalla y prioridad

### Pantalla: Álbum (`AlbumUI`)
- CloseButton 42×42 px (línea 998) — **prioridad alta**
- LayoutElement minHeight 32 (línea 799) — **prioridad media**

### Pantalla: Teléfono (`PhoneUIController.cs`)
- Badge botón 26×26 px (línea 922) — **prioridad alta** (más pequeño detectado)
- Ícono pestaña 40×40 px (línea 895) — prioridad media

### Pantalla: Cocina / Estación (`CookStationUI`, `KitchenStationView`, `MicrowaveUI`)
- CloseBtn 46×46 px (líneas 109, 227) — prioridad media
- Cancel × 32×32 px (línea 94) — **prioridad alta**
- Textos 11–13 pt (líneas 418, 451, 471, 535, 648) — **prioridad alta** (R28)

### Pantalla: Taller/Crafting (`CraftingUI`)
- CloseRt 46×46 px (línea 176) — prioridad media
- Botón 85×42 px (línea 435) — prioridad media

### Pantalla: Comandas/Order board (`OrderBoardInitializer`)
- CloseButton 44×44 px (líneas 215-220) — prioridad media (umbral)
- Footer 36 (líneas 324-325) — pendiente verificación

### Pantalla: Huerta/Cultivos (`CropSelectionUI`)
- CloseBtn 44×44 px (línea 126) — prioridad media (umbral)
- PlantButton 136×32 px (línea 382) — prioridad media

### Pantalla: Conservas (`PreservationUI`)
- Textos 11–12 pt (líneas 392, 419, 487, 578) — **prioridad alta** (R28)

### Pantalla: Expansión (`ExpansionUI`)
- CloseRt 46×46 px (línea 67) — prioridad media

### Pantalla: Tienda/Vendedor (`VendorUI`)
- CloseRt 50×50 px (línea 149) — cumple, sin acción

---

## 8. Conclusiones y acciones recomendadas

1. **Corregir inmediatamente (prioridad alta):** `AlbumUI.cs:998` (42×42), `KitchenStationView.cs:94` (32×32 cancel), `PhoneUIController.cs:922` (26×26 badge), y todos los textos `< 14 pt` en `MicrowaveUI` y `PreservationUI` (R28).
2. **Normalizar close buttons a 48×48 px:** `CookStationUI` (109, 227), `CraftingUI` (176), `DaySummaryUI` (296), `ExpansionUI` (67), `OrderBoardInitializer` (215-220), `CropSelectionUI` (126).
3. **Ajustar alto de botones a ≥ 44 px:** `CropSelectionUI.cs:382` (32→44), `CraftingUI.cs:435` (42→44), `KitchenEquipmentView.cs:23` (40→44).
4. **Verificar `OrderBoardInitializer.cs:324-325`** para descartar falso positivo de touch target.
5. No se modifica ningún archivo de código; este reporte solo documenta los hallazgos.

---

_Fin del reporte. Solo se creó `Reports/L4_12/AGY/AUDIT_BOTONES_TACTILES.md`; no se editaron scripts, escenas ni assets._
