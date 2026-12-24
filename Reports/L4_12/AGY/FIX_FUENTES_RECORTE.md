# FIX_FUENTES_RECORTE — Corrección de Recortes Tipográficos a 14 pt (`Fredoka-Bold`)

- **Fecha**: 2026-12-24
- **Alcance**: `CharacterCardUI.cs`, `StaffMenuUI.cs`, `MarketUI.cs`, `VendorUI.cs`.
- **Fuente medida**: `Assets/_Projet/Art/UI/Fonts/Fredoka-Bold.ttf` a `14 pt` (escala normal `1.0`) y `19 pt` (escala máxima `1.35` en `UIFontHelper.MaxTextScale`).
- **Restricciones verificadas**: Ningún `fontSize` ni `resizeTextMinSize` bajó de `14`, `resizeTextMaxSize >= resizeTextMinSize` en todos los BestFit, sin `while` sin límite, sin cambios en `SaveManager.cs`, `QuestSO.cs`, `SaveData.cs`, arte o escenas.

---

## 1. Medición y Ajustes por Archivo

### 1.1 [CharacterCardUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/CharacterCardUI.cs)
- **Hallazgo**:
  - `"En restaurante"` mide `102 px` de ancho en `Fredoka-Bold` a `14 pt` (`131 px` a `19 pt`), y el nombre más largo de `CharacterSO` (`"Diego Vallenar"`) mide `100 px` a `14 pt` (`130 px` a `19 pt`).
  - La tarjeta procedural tenía `100x130` con franjas de `36.4 px` de alto (`0.28` de `130`), sin margen lateral y con `iconRT` de `54x54` en `anchorY = 0.78`.
- **Corrección aplicada**:
  - Tarjeta procedural base ampliada a `114x144` (alineada con `StaffMenuUI`), manteniendo compatibilidad con `GridLayoutGroup` externos de `100x130` (como `HelperIntroDialogUI`).
  - `iconRT` ajustado a `48x48` en `anchorY = 0.80` (parte inferior en `0.615` a `130 px` de alto).
  - `nameRT` en `anchorY = [0.30, 0.60]` (`39 px` de alto en `100x130`, `43.2 px` en `114x144`) con margen lateral `offsetMin = (2, 0)`, `offsetMax = (-2, 0)` para envolver `"Diego Vallenar"` en 2 líneas limpias sin tocar bordes ni superponer el ícono.
  - `statusRT` en `anchorY = [0.00, 0.30]` (`37 px` útiles en `100x130`, `41.2 px` en `114x144`) con `offsetMin = (2, 2)`, `offsetMax = (-2, 0)`: a `114 px` `"En restaurante"` entra en 1 línea (`102 <= 110`); a `100 px` envuelve en 2 líneas (`"En"` + `"restaurante"`) dentro de `37 px`.
  - `ConfigureCaption`: `resizeTextMinSize = 14`, `resizeTextMaxSize = Mathf.Max(14, label.fontSize)`.

### 1.2 [StaffMenuUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/StaffMenuUI.cs)
- **Medición de botones (`CreateButton`, `height >= 56`, ancho útil `size.x - 12`)**:
  - `"Uniforme Negro"` (`103 px` a `14 pt`, `141 px` a `19 pt`) y `"Uniforme Blanco"` (`109 px` a `14 pt`, `147 px` a `19 pt`) en `133 px`: caben en 1 línea a `14 pt` y en 2 líneas dentro de `50 px` de alto a `19 pt`.
  - `"CAMBIAR AYUDANTE"` (`144 px` a `14 pt`, `193 px` a `19 pt`) en `183 px`: cabe en 1 línea a `14 pt` y envuelve en 2 líneas dentro de `50 px` a `19 pt`.
  - `"RETIRAR"` (`58 px`), `"Negro"` (`40 px`), `"Blanco"` (`46 px`), `"CONFIRMAR"` (`81 px`), `"VOLVER"` (`56 px`), `"✕"`: caben en 1 línea en todos los casos.
- **Corrección aplicada**:
  - `glg.cellSize` subido de `(114, 134)` a `(114, 144)` para dar holgura vertical completa a `CharacterCardUI` incluso con escala tipográfica `1.35x`.
  - En `CreateButton`: explicitado `t.horizontalOverflow = HorizontalWrapMode.Wrap`, `t.verticalOverflow = VerticalWrapMode.Truncate` y `t.resizeTextMaxSize = Mathf.Max(14, UIFontHelper.ScaleFontSize(14))`.

### 1.3 [MarketUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/MarketUI.cs)
- **Medición de pestañas (`CategoryTabs`, 5 botones en `HorizontalLayoutGroup`)**:
  - `"TODOS"` (`47 px`), `"🥩 CARNES"` (`68 px`), `"🥕 VEGETALES"` (`94 px`), `"🌾 DESPENSA"` (`85 px`), `"🍯 PROCESADOS"` (`105 px` a `14 pt`, `140 px` a `19 pt`).
  - En un panel de ~600 px de ancho, cada pestaña dispone de ~101 px, por lo que `"🍯 PROCESADOS"` (`105 px`) puede envolver a 2 líneas; con `36 px` de alto quedaba al límite.
- **Corrección aplicada**:
  - Altura de `CategoryTabs` aumentada de `36f` a `44f` (en `anchoredPosition.y = -64f`, debajo del título que termina en `-60f`), con padding interno `offsetMin = (4, 2)`, `offsetMax = (-4, -2)`.
  - Explicitado `HorizontalWrapMode.Wrap`, `VerticalWrapMode.Truncate` y `resizeTextMaxSize = Mathf.Max(14, UIFontHelper.ScaleFontSize(14))`.

### 1.4 [VendorUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/VendorUI.cs)
- **Medición de textos**:
  - Saludos de NPCs (`NPCSO.greetingDialogue`) en `394 px` a `14 pt`: 8 comerciantes miden 2 líneas en métrica base (y pueden pasar a 3 líneas con el padding/kerning de Unity o modificadores de `DialogueManager`), y `Chef Matías` mide 15 líneas. El `GreetingViewport` anterior (`394x38`) solo mostraba 2 líneas sin scroll.
  - `restockTimerText`: `"Rotación de recetas: faltan 10 días"` (`233 px` a `14 pt`, `298 px` a `19 pt`) cabe en 1 línea dentro de `394x22`.
  - `merchantBondText`: línea más larga (`"Relación Nv. 10 · Descuento 25% · historia completa"`) mide `336 px` a `14 pt` (`442 px` a `19 pt`), por lo que sus 2 líneas caben cómodamente en `710x48`.
  - `BuildDefaultItemCard` (`stockT`): `"Stock disponible: 999/999"` mide `169 px` a `14 pt` (`218 px` a `19 pt`), cabe en `400x22` sin alcanzar `Price`.
  - `CreateMerchantMissionCard` (`detailT`): usa `HorizontalWrapMode.Wrap` y calcula dinámicamente `detailHeight = Mathf.Max(52f, Mathf.Ceil(detailT.preferredHeight) + 2f)` ajustando tarjeta y `LayoutElement`.
- **Corrección aplicada**:
  - `DialogueBanner` ampliado de `414x66` a `414x86`.
  - `GreetingViewport` ampliado de `394x38` a `394x58` (`anchoredPosition = (10, -4)`), permitiendo leer 3 líneas completas a `14 pt` sin recortes y manteniendo `ScrollRect` vertical para saludos largos como el de Chef Matías.
  - `restockTimerText` reubicado en `y = -74` (`394x22`) dentro de `DialogueBanner`; `merchantBondText` en `y = -102` (`710x48`); y `VendorScroll.anchorMax.y` ajustado de `0.76f` a `0.72f` para evitar superposición con el encabezado.
  - `FitVendorLabel`: `resizeTextMaxSize = Mathf.Max(14, label.fontSize)`.

---

## 2. Verificación (`python Reports/Dispatch/precompila.py`)

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (154 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```
