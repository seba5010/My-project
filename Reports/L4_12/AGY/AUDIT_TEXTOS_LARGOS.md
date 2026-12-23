# Auditoría de Textos Largos — Villa del Chef

**Ámbito:** UI (uGUI `Text` / `RectTransform`) bajo `Assets/_Projet/Scripts/UI/` y `Assets/_Projet/Scripts/Phone/`.
**Objetivo:** Detectar campos de texto donde contenido dinámico largo (nombres de recetas, ingredientes, días, títulos de canciones, etc.) pueda ser **cortado visualmente** por ancho fijo u `horizontalOverflow = Overflow`.
**Regla del proyecto:** No editar código; solo informe. Salida única: este archivo.

---

## 1. Casos protegidos (bajo riesgo de corte)

Estos campos usan `Wrap`, `bestFit`, o layouts expansivos que crecen con el texto. No se espera corte.

| # | Archivo:línea | Campo / contexto | Protección | Texto dinámico más largo (real en repo) | ¿Corta? | Nota |
|---|---|---|---|---|---|---|
| 1 | `PhoneUIController.cs:3584` `AddLabel` | Etiqueta genérica reutilizable | `horizontalOverflow = Wrap`, `verticalOverflow = Truncate`, ancho del padre o pantalla completa | — | No | `Wrap` envuelve; `Truncate` solo recorta sobrante vertical si excede `preferredHeight`. |
| 2 | `PhoneUIController.cs:3617` `AddFullText` | Etiqueta ancho completo | `Wrap` + `Truncate`; `anchorMin=zero, anchorMax=one`, offsets 0 | — | No | Ocupa todo el ancho del contenedor padre. |
| 3 | `PhoneUIController.cs:1548` `ShowDishMenu` | Nombre de plato en menú | `AddLabel(meta, DishName(recipe), 20, …, true)`; columna `meta` con `flexibleWidth=1`, `childForceExpandWidth=true` | `"Preparar Tiras de Vacuno Salteadas / Fritas"` (43 chars) | No | La columna se expande; `Wrap` ajusta a varias líneas. |
| 4 | `PhoneUIController.ProductCardLayout.cs:35-57` `ConfigureName` | Nombre de producto en tarjeta | `resizeTextForBestFit=true`, minSize=14, maxSize=fontSize, `Wrap`, ancho fijo 260 px | Nombres de producto (ingredientName, máx. 34 chars) | No | `bestFit` encoge la fuente hasta 14; `Wrap` permite varias líneas. |
| 5 | `PhoneUIController.cs:2186-2200` `nameTxt` | Nombre de ingrediente (tienda) | `resizeTextForBestFit=true`, min=14, max=15; anclajes 4%–96%, offset 0 | `"Tortillas de Maíz Tradicionales"` (34 chars) | No | `bestFit` + ancho flexible del padre. |
| 6 | `PhoneUIController.cs:2013-2023` `FitShopText` | Botones de tienda | `bestFit` en shop buttons | — | No | `bestFit` protege contra desbordamiento horizontal. |
| 7 | `PhoneUIController.MusicUnified.cs` | Títulos Radio Elqui | `Wrap` + layouts expansivos | Títulos de pista desde `musica_usuario.json` / dispositivo | No | `Wrap` permite ajuste; no hay ancho fijo sin contención. |
| 8 | `PhoneUIController.Apps.cs` | App "Mi día" | `AddLabel` con `Wrap` | — | No | Misma protección que `AddLabel` genérico. |
| 9 | `PhoneUIController.cs:3638` `AddInfoText` | Texto informativo en tarjeta | Llama a `AddLabel(..., Wrap)` dentro de `AddCard` con padding 12/12 | — | No | La tarjeta ocupa el ancho del contenedor; `Wrap` envuelve. |

---

## 2. Casos expuestos / a evaluar

Estos campos usan `horizontalOverflow = Overflow` o ancho fijo sin `Wrap`/`bestFit`. Son los candidatos a corte visual.

| # | Archivo:línea | Campo | Ancho actual | Texto más largo displayable | ¿Corta? | Solución sugerida |
|---|---|---|---|---|---|---|
| A | `PhoneUIController.cs:2537` `ltText` | Total de línea de carrito | `LayoutElement` fijo **96 px** (líneas 2526-2527) | `ChileanCurrency.Format(lineTotal)` (monto corto, ej. "$1.200") | Bajo | Texto corto (número de moneda). Bajo riesgo. Considerar `Wrap` o ancho flexible si los precios pueden crecer. |
| B | `DayNightClockUI.cs:280` `timeText` | Reloj HUD | `sizeDelta` **120 × 18 px** | `"12:00 PM"` (8 chars, font 14) | No (actual) | `"12:00 PM"` cabe en 120 px a 14 pt. Mantener vigilado si el formato cambia. |
| C | `DayNightClockUI.cs:308` `dayText` | Día + intervalo HUD | `sizeDelta` **120 × 16 px** | `"Día {day} • {intervalShort}"` (ej. `"Día 1 • Almuerzo"`) | Posible | El formato dinámico puede crecer: `"Día 99 • [nombre largo del intervalo]"`. Con 120 px y font 14, textos largos se desbordan (Overflow no envuelve). **Cambiar a `Wrap` o ampliar el ancho del `RectTransform`.** |
| D | `FloatingTextManager.cs:139` `txt` | Texto flotante transitorio (world space) | `rt.sizeDelta = new Vector2(3f, 1f)` (mundo, no UI px) | Texto flotante breve (daño, monedas, notificaciones) | No (transitorio) | `horizontalOverflow = Overflow` en world space con canvas 16 PPU; el texto es breve y efímero (duración 1.0 s). Bajo riesgo, pero revisar si textos largos de notificación pueden salirse del área visible. |

---

## 3. Caso adicional fuera de UI (mencionado para trazabilidad)

| # | Archivo:línea | Campo | Contexto |
|---|---|---|---|
| E | `OrderCardUI.cs:141` `recipeNameText` | `recipeNameText.text = _orderInfo.RecipeName` | UI TextMesh/Unity UI en carta de comanda. Receta más larga real: `"Preparar Tiras de Vacuno Salteadas / Fritas"` (43 chars). No se encontró `horizontalOverflow` en este archivo; revisar si el ancho del contenedor permite el nombre completo. |
| F | `CustomerController.cs:604` `recipeNameText` | Burbuja de mundo (TextMesh, no UI Text) | Fuera de alcance de esta auditoría de UI, pero relevante por longitud de nombre de receta. |

---

## 4. Datos de referencia (máximos reales en repositorio)

- **recipeName más largo** (`.asset` en `Assets/_Projet/Resources/Recipes/`): `"Preparar Tiras de Vacuno Salteadas / Fritas"` — **43 caracteres** — en `prep_freir_ing_carne_vacuno.asset` y `prep_freir_ing_meat.asset` (línea 20).
- Otros largos: `"Preparar Presa de Pollo Cocida en Caldo"` (38), `"Preparar Vienesa Asada a la Parrilla"` (35), `"Preparar Cebolla Asada Caramelizada"` (35), `"Preparar Choclo Asado a las Brasas"` (33), `"Pastel de Choclo de la Abuela"` (30), `"Salmón Grill con Papa Asada"` (27).
- **ingredientName más largo** (`.asset` en `Resources/`): `"Tortillas de Maíz Tradicionales"` — **34 caracteres** — en `ing_tortilla.asset`.
- `dayText` formato real (líneas 111-114 de `DayNightClockUI.cs`): `$"Día {day}"` o `$"Día {day} • {intervalShort}"`. El nombre del intervalo proviene de `WorldClockManager.Instance.CurrentIntervalName`.
- `musica_usuario.json` reside en `Application.persistentDataPath/RadioElqui/musica_usuario.json` (`UnifiedMusicHub.cs:120`) — **no está en el repositorio**, por lo que no se pudo auditar la longitud real de títulos de canciones de usuario.
- `Missions.cs` como archivo independiente no existe; la lógica de misiones está en `PhoneUIController.Missions.cs` (`Assets/_Projet/Scripts/UI/`). No se encontró texto largo expuesto sin protección en las secciones revisadas (líneas 495-542 usan `AddFullText` + `bestFit`).

---

## 5. Recomendación resumida

1. **Prioridad:** `DayNightClockUI.cs:308` (`dayText`) — ancho fijo 120 px + `Overflow` con texto dinámico `"Día N • Intervalo"`; cambiar a `Wrap` o ampliar el contenedor.
2. **Secundaria:** `PhoneUIController.cs:2537` (`ltText`) — monitorear si los totales de carrito pueden exceder 96 px; bajo riesgo actual.
3. **Verificación pendiente:** `OrderCardUI.cs:141` — confirmar ancho del contenedor de `recipeNameText` vs. receta de 43 chars.
4. **No acción:** los casos protegidos (tabla 1) y el texto flotante transitorio (tabla 2, caso D).
