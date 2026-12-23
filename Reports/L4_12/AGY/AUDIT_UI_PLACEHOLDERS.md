# AUDIT UI Placeholders (R27) — Restaurante

- Fecha: 2026-12-22
- Alcance (solo lectura, código verificado): `InventoryUI`, `BuildUI`, `MarketUI`, `PhoneUIController` (tienda/recetario/misiones), `CookStationUI`, `QuestUI`, `RecipeMasteryUI`, `OrderBoardUI/Initializer`, `TableOrderNotesUI`.
- Regla auditada: AGENTS.md R27 (placeholders blancos, `Transform.Find` no recursivo con `IconFrame`, textos de producto < 250 px, scroll sin `RectMask2D`, fallback de icono sin consultar `IngredientSO`).
- Nota: no se ejecutó Unity; no se modificó código/arte/escenas.

## Hallazgos (12)

### 1) InventoryUI — icono de insumo puede quedar blanco (null sprite)
- Severidad: Alta
- Archivo: `Assets/_Projet/Scripts/UI/InventoryUI.cs:478-480`
- Escenario: ingrediente en despensa sin `icon` asignado (o referencia perdida) => `Image` queda habilitada con color blanco por defecto.
- Arreglo (2 líneas):
```csharp
iconImg.sprite = ing.icon;
iconImg.enabled = ing.icon != null; // evita placeholder blanco R27
```

### 2) InventoryUI — icono de mueble en almacén puede quedar blanco (null sprite)
- Severidad: Alta
- Archivo: `Assets/_Projet/Scripts/UI/InventoryUI.cs:403-406`
- Escenario: `FurnitureSO.shopIcon` nulo en tarjeta "Almacén de Objetos" => `Image` visible en blanco.
- Arreglo (2 líneas):
```csharp
iconImg.sprite = furn.shopIcon;
iconImg.enabled = furn.shopIcon != null; // evita placeholder blanco R27
```

### 3) InventoryUI — nombres de producto con ancho < 250 px
- Severidad: Media
- Archivo: `Assets/_Projet/Scripts/UI/InventoryUI.cs:411-412` y `Assets/_Projet/Scripts/UI/InventoryUI.cs:485-486`
- Escenario: tarjetas de inventario (mueble 135 px / insumo 130 px) muestran nombres largos truncados en móvil/PC.
- Arreglo (2 líneas):
```csharp
nameRT.sizeDelta = new Vector2(250, 30); // mínimo R27
// ajustar rt.sizeDelta/card layout acorde para no solapar badge/botón
```

### 4) MarketUI — icono de producto puede quedar blanco y sin fallback canónico
- Severidad: Alta
- Archivo: `Assets/_Projet/Scripts/UI/MarketUI.cs:361-363`
- Escenario: ingrediente comprable con `icon` nulo en catálogo de mercado => cuadro blanco; además no consulta `Resources.Load<IngredientSO>("Ingredients/"+id).icon` como fallback.
- Arreglo (2 líneas):
```csharp
Sprite icon = ing.icon != null ? ing.icon : Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID)?.icon;
iconImg.sprite = icon; iconImg.enabled = icon != null;
```

### 5) MarketUI — nombre/stock de producto con ancho < 250 px
- Severidad: Media
- Archivo: `Assets/_Projet/Scripts/UI/MarketUI.cs:368-370` (nombre 150 px) y `Assets/_Projet/Scripts/UI/MarketUI.cs:381-383` (stock 150 px)
- Escenario: nombres como "Pimiento Rojo / Procesados" se comprimen/truncan en la tarjeta de compra.
- Arreglo (2 líneas):
```csharp
nameRT.sizeDelta = new Vector2(250, 28);
stockRT.sizeDelta = new Vector2(250, 20);
```

### 6) BuildUI — catálogo sin configuración de scroll/máscara en código
- Severidad: Alta
- Archivo: `Assets/_Projet/Scripts/UI/BuildUI.cs:253-270` (puebla `itemsContainer`); sin `UIScrollHelper.EnsureScrollRectSetup`/`RectMask2D`/`ScrollRect` en todo el archivo.
- Escenario: catálogo de construcción con muchos muebles/estaciones desborda el panel y no garantiza máscara de recorte táctil/rueda (a diferencia de Inventario/Market/Quest que sí lo configuran).
- Arreglo (2 líneas):
```csharp
if (itemsContainer != null) UIScrollHelper.EnsureScrollRectSetup(itemsContainer, isGrid: true, columns: 4);
foreach (Transform child in itemsContainer) { /* limpiar hijos */ }
```

### 7) BuildUI — icono de mueble puede quedar blanco cuando no hay sprite
- Severidad: Alta
- Archivo: `Assets/_Projet/Scripts/UI/BuildUI.cs:327-334`
- Escenario: `FurnitureSO.shopIcon` nulo (item no bloqueado, no misterioso) => `iconImg.sprite = null` pero la `Image` queda habilitada con color blanco por defecto.
- Arreglo (2 líneas):
```csharp
iconImg.sprite = (mysterySprite != null) ? mysterySprite : item.shopIcon;
iconImg.enabled = iconImg.sprite != null; // ocultar si no hay icono canónico
```

### 8) BuildUI — nombre de producto con ancho efectivo < 250 px
- Severidad: Media
- Archivo: `Assets/_Projet/Scripts/UI/BuildUI.cs:310-312` (card 130 px) y `Assets/_Projet/Scripts/UI/BuildUI.cs:338-349` (nombre anclado al ancho completo de la card)
- Escenario: nombres de muebles/estaciones en catálogo de construcción se muestran en tarjeta de 130 px de ancho, por debajo del mínimo R27 de 250 px.
- Arreglo (2 líneas):
```csharp
crt.sizeDelta = new Vector2(260, 150);
prt.anchorMax = new Vector2(1f, 0.20f); // mantener layout; nombre usa ancho completo >=250
```

### 9) PhoneUIController (Tienda) — nombre de producto en grilla con ancho efectivo < 250 px
- Severidad: Media
- Archivo: `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1787-1792` (celda 184 px) y `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2134-2148` (nombre anclado 0.04–0.96 => ~169 px)
- Escenario: catálogo del teléfono muestra nombres de insumos en cards de 184 px; nombres largos dependen de auto-fit pequeño (< 250 px útil).
- Arreglo (2 líneas):
```csharp
pglg.cellSize = new Vector2(260, 206); // da >=239-250 px útiles al nombre
pglg.constraintCount = 1; // o recalcular columnas por ancho disponible
```

### 10) QuestUI — icono de misión puede quedar blanco (null sprite)
- Severidad: Media
- Archivo: `Assets/_Projet/Scripts/UI/QuestUI.cs:319-321`
- Escenario: `QuestSO.icon` nulo => la `Image` del icono queda activa y blanca en la tarjeta de misión.
- Arreglo (2 líneas):
```csharp
iconImg.sprite = aq.questData.icon;
iconImg.enabled = aq.questData.icon != null; // evita cuadro blanco R27
```

### 11) RecipeMasteryUI — iconos de receta/pista pueden quedar blancos (null sprite)
- Severidad: Alta
- Archivo: `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:453-455` y `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:557-559`
- Escenario: receta en recetario/maestría o pista sin `icon` => `Image` blanca visible en lista (UI recetario).
- Arreglo (2 líneas):
```csharp
img.sprite = recipe.icon;
img.enabled = recipe.icon != null; // ocultar placeholder blanco R27
```

### 12) PhoneUIController (Misiones) — estado de `RectMask2D`/ancho de texto
- Severidad: Baja (observación verificada, sin defecto de máscara)
- Archivo: `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:241-246` (garantiza `RectMask2D` en viewport) y `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:686-697` (título/objetivo usan layout flexible, sin `sizeDelta` fijo < 250).
- Escenario: la app de Misiones del teléfono cumple máscara de scroll en código; no se halló `Transform.Find("IconFrame")` ni fallback de icono de ingrediente en esta vista.
- Arreglo (2 líneas):
```csharp
// Sin cambio funcional requerido para R27 en esta vista.
// Mantener esta guarda de RectMask2D al tocar el layout en futuros cambios.
```

## Comprobaciones R27 sin hallazgo confirmado
- `Transform.Find` no recursivo con `IconFrame`: se encontró uso defensivo en `VendorUI.cs:827` (`Find("IconFrame/Icon") ?? Find("Icon")`), no falla por `IconFrame`. No se observaron otros `Find("Icon*")` en UIs de restaurante auditadas.
- `CookStationUI`: iconos de receta/ingredientes se crean con `KitchenReferenceLayout.Image(...)` que deshabilita si sprite es nulo (`KitchenReferenceLayout.cs:31`).
- Scroll/máscara presentes en código: `InventoryUI` y `MarketUI` usan `UIScrollHelper.EnsureScrollRectSetup` (`InventoryUI.cs:203`, `MarketUI.cs:179`); `QuestUI` usa `EnsureScrollRectSetup` (`QuestUI.cs:242`); `CookStationUI` añade `RectMask2D`/`ScrollRect` (`CookStationUI.cs:253-257, 562-565, 646-648`); `OrderBoardInitializer` añade `RectMask2D` (`OrderBoardInitializer.cs:272`); `PhoneUIController` crea viewport con `RectMask2D` (`PhoneUIController.cs:935`).
- Fallback de icono consultando `IngredientSO`: `PhoneUIController.ApplyShopIcon` sí consulta `Resources.Load<IngredientSO>("Ingredients/"+ingredientID)` (`PhoneUIController.cs:2069-2081`) — conforme.
