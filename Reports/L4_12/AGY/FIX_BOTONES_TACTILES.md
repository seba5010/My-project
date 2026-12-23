# FIX_BOTONES_TACTILES

**Fecha:** 2026-12-23
**Objetivo:** Llevar todos los botones y zonas táctiles reales auditadas en `Reports/L4_12/AGY/AUDIT_BOTONES_TACTILES.md` (y hallazgos adicionales verificados en los 9 archivos objetivo) a un mínimo de **44 px** (ideal **48 px**) en alto y ancho para Android, manteniendo el aspecto visual sin solapamientos y garantizando `SetAsLastSibling()` en todos los botones de cierre/cancelar (AGENTS.md §4.6.1).

---

## 1. Cambios aplicados (tamaño antes y después)

| Archivo | Elemento | Tamaño antes | Tamaño después | Estrategia / Notas |
|---|---|---:|---:|---|
| `Assets/_Projet/Scripts/UI/KitchenStationView.cs` | `CancelPreparation` (`×`) | 32×32 px | **48×48 px** | Agrandado directo en `board` (460×210, centro 435,33) sin solapar pasos ni reloj; añadido `cancel.SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/KitchenStationView.cs` | `RoleChoices/Chef` | 124×30 px | **124×48 px** (zona tocable) | Dibujo mantenido en 124×30 px para no solapar `ActiveStepLabel`; añadido hijo `TouchHitZone` (`Image` transparente `raycastTarget = true` de 124×48 px). |
| `Assets/_Projet/Scripts/UI/KitchenStationView.cs` | `RoleChoices/Helper` (`Ayudante`) | 124×30 px | **124×48 px** (zona tocable) | Dibujo mantenido en 124×30 px; añadido hijo `TouchHitZone` (`Image` transparente `raycastTarget = true` de 124×48 px). |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | `CloseBtn` (fallback `EnsureLayoutIntegrity`) | 46×46 px | **48×48 px** | Normalizado a 48×48 px; mantiene `SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | `CloseBtn` (`BuildHeader`) | 46×46 px | **48×48 px** | Normalizado a 48×48 px (y texto `Cross` centrado en 24,24 de 48×48); mantiene `SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | `ChooseChef` | 175×33 px | **175×48 px** (zona tocable) | Dibujo mantenido en 175×33 px; añadido hijo `TouchHitZone` (`Image` transparente `raycastTarget = true` de 175×48 px). |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | `ChooseHelper` (`Ayudante`) | 175×33 px | **175×48 px** (zona tocable) | Dibujo mantenido en 175×33 px; añadido hijo `TouchHitZone` (`Image` transparente `raycastTarget = true` de 175×48 px). |
| `Assets/_Projet/Scripts/UI/AlbumUI.cs` | `CloseButton` (`×`) | 42×42 px | **48×48 px** | Agrandado de 42×42 a 48×48 px; mantiene `SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/AlbumUI.cs` | `Button_View` (`LayoutElement.minHeight`) | minHeight 32 px (ancho 100) | **minHeight 44 px** (ancho 100) | Ajustado en `CreatePostalItemPrefab` para cumplir ≥ 44 px sin desbordar la tarjeta de postal. |
| `Assets/_Projet/Scripts/UI/CropSelectionUI.cs` | `CloseBtn` (`×`) | 44×44 px | **48×48 px** | Normalizado a 48×48 px; añadido `closeButton.transform.SetAsLastSibling()` en creación y en `OpenForPlot()`. |
| `Assets/_Projet/Scripts/UI/CropSelectionUI.cs` | `PlantButton` (`Sembrar`) | 136×32 px | **136×44 px** | Alto subido a 44 px y `GridLayoutGroup.cellSize` ajustado de 160×200 a 160×212 px para evitar solapamiento con `CostText`. |
| `Assets/_Projet/Scripts/UI/CraftingUI.cs` | `CloseBtn` (`×`) | 46×46 px | **48×48 px** | Normalizado a 48×48 px; añadido `closeButton.transform.SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/CraftingUI.cs` | `ProduceBtn` (`Elaborar`) | 85×42 px | **85×48 px** | Alto subido de 42 a 48 px dentro de tarjeta de 80 px de alto (sin solapamientos). |
| `Assets/_Projet/Scripts/UI/KitchenEquipmentView.cs` | `Close` (`×`) | 48×40 px | **48×48 px** | Alto subido de 40 a 48 px (sin solapar `Title`); añadido `closeBtn.transform.SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/DaySummaryUI.cs` | `CloseBtn` (`X`) | 44×44 px | **48×48 px** | Normalizado a 48×48 px; mantiene `SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/ExpansionUI.cs` | `CloseBtn` (`×`) | 46×46 px | **48×48 px** | Normalizado a 48×48 px; añadido `closeButton.transform.SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs` | `CloseButton` (`×`) | 44×44 px | **48×48 px** | Normalizado `sizeDelta` y `LayoutElement` (`min/preferred`) a 48×48 px; añadido `closeBtn.transform.SetAsLastSibling()`. |
| `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs` | `ViewTableButton` (`Ver mesa`) | 120×36 px | **120×44 px** | Hallazgo adicional detectado en código: alto subido de 36 a 44 px (`sizeDelta` y `LayoutElement`). |

---

## 2. Falsos positivos verificados en código

- **`OrderBoardInitializer.cs:324-325` (`Footer`, minHeight 36 px):** Verificado en `CreateFooter()`. Solo contiene un `Text` (`OrdersCountText`, `"Sin comandas pendientes"`); no posee componente `Button` ni `Image`. **No es una zona táctil**, por lo que se mantiene sin cambios.

---

## 3. Hallazgos pendientes (fuera de alcance / otros agentes)

- **`PhoneUIController.cs`:**
  - Línea 922: badge `26×26 px` (no editado por restricción explícita).
  - Línea 895: ícono de pestaña `40×40 px` (no editado por restricción explícita).
- **Textos `< 14 pt` (regla R28, no son botones táctiles):**
  - `MicrowaveUI.cs` (líneas 418, 451, 471, 535, 648) y `PreservationUI.cs` (líneas 392, 419, 487, 578) quedan sin modificar en esta tarea enfocada a botones y zonas táctiles.
- **Archivos de radio/música, `Assets/_Projet/Scripts/Customers/` y `Workers/`:** No tocados por restricción explícita.

---

## 4. Verificación

- Se creó la suite EditMode `Assets/_Projet/Scripts/Core/Editor/FixBotonesTactilesEditModeTests.cs` verificando dimensiones táctiles ≥ 44 px, `TouchHitZone` transparente cuando aplica, `SetAsLastSibling()` en botones de cierre/cancelar y que `OrderBoardInitializer.Footer` no es un botón.
- **Nota:** Unity no fue ejecutado por restricción explícita del usuario.
