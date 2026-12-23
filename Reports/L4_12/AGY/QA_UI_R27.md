# QA_UI_R27 — Auditoría R27/R28 de Pantallas UI del Restaurante (1080x2400 apaisado y 1280x720)

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Alcance**: Revisión estática de código sobre:
  - `Assets/_Projet/Scripts/UI/InventoryUI.cs`
  - `Assets/_Projet/Scripts/UI/CookStationUI.cs`
  - `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`
  - `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
  - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`
  - `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`
- **Restricciones cumplidas**: Sin ejecución de Unity, sin comandos `git`, sin tocar arte, escenas, `SaveData.cs` ni fórmulas.

---

## 1. Resumen de Criterios Evaluados (R27 / R28)

1. `Image` con `sprite == null` visibles como cuadro blanco.
2. Textos truncados o solapados (evaluado para `1080x2400` apaisado / `2400x1080` y `1280x720`).
3. Tamaños de fuente divididos por escala o menores a `14 pt`.
4. Listas con scroll sin `RectMask2D`.
5. Botones de cierre que no quedan al frente (`SetAsLastSibling`).
6. Fondos/elementos no interactivos con `raycastTarget = true` bloqueando el HUD.

---

## 2. Hallazgos Confirmados y Corregidos

### 2.1 `InventoryUI.cs`
- **Hallazgo 1 (`InventoryUI.cs:77-189`, `268-274`) — Botón de cierre sin `SetAsLastSibling()`**:
  - `EnsureLayoutIntegrity()` crea o configura `closeButton` antes de `SetupInventoryTabs(root)`, por lo que `InventoryTabs` queda como hermano posterior en `root`. Además `Open()` tampoco llamaba `closeButton.transform.SetAsLastSibling()`.
  - **Corrección**: Añadido `closeButton.transform.SetAsLastSibling()` al final de `EnsureLayoutIntegrity()` y en `Open()`.
- **Hallazgo 2 (`InventoryUI.cs:364-367`, `437-446`) — Higiene de `Image` de íconos en tarjetas**:
  - Los `iconImg` de `CreateFurnitureCard` y `CreateItemCard` mantenían `raycastTarget = true` por defecto (y `CreateItemCard` omitía `preserveAspect = true`).
  - **Corrección**: Asignado `iconImg.raycastTarget = false` en ambos y `iconImg.preserveAspect = true` en `CreateItemCard`. Ya contaban con `iconImg.enabled = icon != null` (sin placeholders blancos).

### 2.2 `CookStationUI.cs`
- **Hallazgo 1 (`CookStationUI.cs:168` vs `675`) — Solapamiento y truncado de `ExperimentButton` sobre `Efficiency`**:
  - En `artboard` (`1350x727`), `ExperimentButton` estaba en `(1040, 514)` con tamaño `180x52` (`x: [950..1130]`, `y: [488..540]`), solapándose directamente con el texto `Efficiency` de `recipeDetail` en `(1100, 517)` de tamaño `305x30` (`x: [947.5..1252.5]`, `y: [502..532]`). Además, el ancho `180` (`170 px` útiles) apretaba `"🧪 Experimentar"` a `24 pt`.
  - **Corrección**: Reubicado `ExperimentButton` a `(1125, 576)` con tamaño `220x48` (`x: [1015..1235]`, `y: [552..600]`), debajo de `Efficiency`, a la derecha de `ChooseHelper`/`ActorSelection` (`x <= 945`) y encima de `DishCarousel` (`y >= 615`), manteniendo `expMinX (1015) > startMaxX (878)` y `> chef/helper`.
- **Hallazgo 2 (`CookStationUI.cs:85-98`) — Botón `CloseBtn` de respaldo con `Image` blanco**:
  - En `EnsureLayoutIntegrity()`, si se creaba `closeBtnObj` de respaldo sin sprite, su `Image` conservaba `Color.white` y no invocaba `SetAsLastSibling()`.
  - **Corrección**: Asignado color rojo de cierre `new Color(0.92f, 0.25f, 0.25f, 1f)` y `closeButton.transform.SetAsLastSibling()`.

### 2.3 `OrderBoardUI.cs`
- **Hallazgo 1 (`OrderBoardUI.cs:36-41`, `111-118`, `250-296`) — Listas con scroll sin garantía de `RectMask2D`**:
  - `OrderBoardUI` usa `scrollRect` / `contentContainer` y `workersContentContainer`, pero no verificaba ni agregaba `RectMask2D` en tiempo de ejecución si el prefab/escena carecía de máscara.
  - **Corrección**: Añadido `EnsureScrollMasks()` / `EnsureScrollMask()` llamado en `Start()` y `Open()` para garantizar `RectMask2D` en el viewport o padre del contenedor si no existe `RectMask2D`/`Mask`.
- **Hallazgo 2 (`OrderBoardUI.cs:288-292`) — Botón de cierre en `Open()`**:
  - `Open()` traía al frente `panelRoot` pero no reafirmaba `closeButton.transform.SetAsLastSibling()`.
  - **Corrección**: Añadido `if (closeButton != null) closeButton.transform.SetAsLastSibling();` en `Open()`.

### 2.4 `RecipeMasteryUI.cs`
- **Hallazgo 1 (`RecipeMasteryUI.cs:503`, `589`, `661`) — Fuentes menores a `14 pt` (violación R28)**:
  - `CreateRecipeMasteryCard` (`detailText`) usaba `12 pt` (`RecipeMasteryUI.cs:503`).
  - `CreateRecipeClueCard` (`clueText`) usaba `12 pt` (`RecipeMasteryUI.cs:589`).
  - `CreateFallbackModal` (`totalStarsText`) usaba `13 pt` (`RecipeMasteryUI.cs:661`).
  - **Corrección**: Elevados los tres a `14 pt`. Ajustadas las alturas de `MasteryCard` (`94 -> 102`, `detailRt.offsetMin.y = 14`), `ClueCard` (`84 -> 92`) y `Summary` (`24 -> 26`, sin invadir `TabsBar` en `-78`) para evitar truncado vertical de las 2 líneas de detalle.
- **Hallazgo 2 (`RecipeMasteryUI.cs:197-205`, `240-250`, `671-785`) — Botón de cierre cubierto por hermanos posteriores**:
  - En `CreateFallbackModal()`, `CloseBtn` se creaba en el paso 5 antes de `TabsBar` (paso 6) y `ScrollContainer` (paso 7) sin llamar nunca a `SetAsLastSibling()`. Tampoco se llamaba en `EnsureLayoutIntegrity()` ni en `Open()`.
  - **Corrección**: Añadido `closeButton.transform.SetAsLastSibling()` en `EnsureLayoutIntegrity()`, `Open()` y `CreateFallbackModal()`.

### 2.5 `PhoneUIController.RecipeBook.cs`
- **Hallazgo 1 (`PhoneUIController.RecipeBook.cs:209-227`) — Tarjeta `RecipePagePaper` ajustada/blanca sin recurso**:
  - Cuando `!known`, `RecipePagePaper` medía `318 px` de alto, mientras sus hijos (`padding 42 + spacing 24 + 62 + 130 + 35 + 30`) sumaban `323 px` (5 px de recorte en el subtítulo inferior). Además pasaba `Color.white` incluso si `bookPaper == null`.
  - **Corrección**: Ampliada la altura `!known` a `328 px` y usado `bookPaper != null ? Color.white : ScreenCreamColor`.

---

## 3. Pantallas Verificadas Sin Bugs Bloqueantes

- **`DaySummaryUI.cs`**: Sin `Image` con `sprite == null` y `Color.white`; `MinFontSize = 14`; sin división de fuente por escala; `CloseButton.SetAsLastSibling()` en `EnsureUI`, `Show` y `RefreshContent`; `OutsideCloseCatcher` inactivo por defecto y `raycastTarget = false` en fondos/textos internos; sin `ScrollRect`. Sin cambios requeridos.

---

## 4. Verificación

- Unity EditMode / PlayMode: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- Revisión de compatibilidad con tests existentes: verificados `UatP0RegressionTests.CookStationUI_LayoutBounds_DiscreteAndNonOverlapping_VDC_UAT_004` y `HUDFixEditModeTests.CookStationUI_ShadeRaycast_RemainsForbiddenTo...` (no afectados; `shade.raycastTarget` preservado intacto).
