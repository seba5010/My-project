# QA_CATALOGO_CONSTRUIR — Auditoría de Catálogo Modo Construir

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Ámbito**: `Assets/_Projet/Scripts/UI/BuildUI.cs` (solo presentación) y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/QaCatalogoConstruirEditModeTests.cs`.
- **Restricciones respetadas**: Sin ejecutar Unity, sin `git`, sin tocar `SaveData.cs`, precios/fórmulas, arte `.png` ni escenas `.unity`.

## Verificación de Requisitos

1. **Tarjetas con icono sin cuadro blanco (`Image.enabled = false` o fallback a `FurnitureSO` / `StationSO`)** — `PASS` (con mejora de fallback)
   - Verificado en `Assets/_Projet/Scripts/UI/BuildUI.cs:402-406` (`iconImg.enabled = icon != null;`).
   - Añadido `ResolveItemSprite(FurnitureSO)` (`Assets/_Projet/Scripts/UI/BuildUI.cs:530-555`) que resuelve en cascada: `item.shopIcon` → `item.spriteFront` → `item.GetDirectionalSprite(0, out _)` → `SpriteRenderer` en `item.prefab` → `StationSO` en `Resources/Stations` si `useExplicitCookingStation`. Si no existe sprite, `iconImg.enabled` queda en `false`.

2. **Nombre de mínimo 250 px y 14 pt sin cortar** — `PASS`
   - Verificado en `Assets/_Projet/Scripts/UI/BuildUI.cs:419-423` y `Assets/_Projet/Scripts/UI/ProductCardLayout.cs:40-56`: ancho de `NameText` = `260 px` (`>= 250 px`), `BestFit` con `resizeTextMinSize = 14`, `horizontalOverflow = HorizontalWrapMode.Wrap`, color `ProductCardLayout.Ink`.

3. **Precio visible en formato chileno con `ChileanCurrency.Format`** — `PASS`
   - Verificado y actualizado en `Assets/_Projet/Scripts/UI/BuildUI.cs:447,452` para invocar directamente `Economy.ChileanCurrency.Format(item.cost)`.

4. **Tarjetas bloqueadas por nivel con nivel requerido claro y sin poder comprarlas** — `PASS`
   - Verificado en `Assets/_Projet/Scripts/UI/BuildUI.cs:376,440-443,461-471`: muestran `🔒 Nivel {item.unlockLevel}` en rojo, fondo e icono oscurecidos, y al pulsar muestran texto flotante sin llamar a `BuildManager.SelectFurnitureToBuild`.

5. **Tarjetas que no se pueden pagar marcadas** — **CORREGIDO**
   - **Hallazgo**: `Assets/_Projet/Scripts/UI/BuildUI.cs` (antes líneas 344-409) no consultaba `EconomyManager.Instance.HasCoins(item.cost)`. Los muebles desbloqueados sin saldo suficiente se renderizaban idénticos a los pagables (mismo fondo, brillo y precio dorado) y no se refrescaban al cambiar las monedas.
   - **Corrección**:
     - Cálculo de `isUnaffordable = !hasPending && !isLocked && economy != null && !economy.HasCoins(item.cost)` (`BuildUI.cs:377`).
     - Fondo diferenciado `Color(0.18f, 0.12f, 0.12f, 0.88f)` (`BuildUI.cs:388`), icono atenuado `Color(0.60f, 0.60f, 0.60f, 0.72f)` (`BuildUI.cs:413`) y etiqueta `"{ChileanCurrency.Format(item.cost)} (Sin fondos)"` en coral-rojo (`BuildUI.cs:447`).
     - Suscripción a `GameEvents.OnCoinsChanged` en `OnEnable`/`OnDisable` (`BuildUI.cs:62,70,78-85`).

6. **Pestañas por categoría funcionales en móvil (`2400x1080`, `1280x720`) y PC** — **MEJORADO**
   - Verificado en `Assets/_Projet/Scripts/UI/BuildUI.cs:141-212,620-650`: las 8 pestañas (`Almacen`, `Disponibles`, `Todos`, `Comedor`, `Cocina`, `Pisos`, `Muros`, `Exterior`) filtran y actualizan su estilo visual.
   - Ampliado `tabsGO` a `anchorMin = (0.04f, 0.88f)`, `anchorMax = (0.96f, 1.14f)` (`BuildUI.cs:151-152`) para mayor holgura en `1280x720`.
   - **Hallazgo adicional (`Btn_Almacen`)**: `CreateFallbackStorageButton()` (`BuildUI.cs:225-234`) posicionaba `Btn_Almacen` en `rotateRt.anchoredPosition.x - 120f` = `-95f` en `02_Restaurant.unity` (donde `RotateBtn` está en `x = 25`), dejándolo 95 px fuera de pantalla por la izquierda. Corregido apilándolo sobre `RotateBtn` cuando `leftCandidate < 8f` (`BuildUI.cs:228-239`).

7. **Scroll con `RectMask2D`** — `PASS`
   - Verificado en `Assets/_Projet/Scripts/UI/BuildUI.cs:303-317` y `ProductCardLayout.ConfigureGrid`: `CatalogViewport` incorpora `RectMask2D` y `ScrollRect`.

8. **Botón cerrar con `SetAsLastSibling` y cierre por `ESC`** — `PASS`
   - Verificado en `BuildUI.cs:139,218,494` (`closeButton.transform.SetAsLastSibling()`) y `BuildUI.cs:500-516` (`IsEscapePressed()` + `UIInputFocusGuard.HandleEscapeForTextFocus()`).

9. **Catálogo no tapa la zona donde se coloca el mueble en móvil (`2400x1080`, `1280x720`)** — **CORREGIDO**
   - **Hallazgo**: Al seleccionar un mueble (`BuildManager.selectedFurniture != null`) o mover un objeto existente (`IsMovingExistingObject`), `BuildPanel` (170–190 px inferiores con `Image.raycastTarget = true` y `CatalogViewport` activo) permanecía desplegado tapando e interceptando toques en la zona inferior del restaurante/cocina en móvil.
   - **Corrección**: Añadido `SyncCatalogPlacementCollapse()` (`BuildUI.cs:506-528`), llamado en `OnEnable()` y `Update()`, que oculta el viewport del catálogo y las pestañas y desactiva `panelBg.raycastTarget` (fondo transparente) mientras `isBuildMode && (selectedFurniture != null || IsMovingExistingObject)`, manteniendo visibles `rotateButton` y `closeButton` y restaurando el catálogo al colocar o cancelar.

## Pruebas EditMode Agregadas

- `Assets/_Projet/Scripts/Core/Editor/QaCatalogoConstruirEditModeTests.cs` (`[Category("VDC_QA_CATALOGO_CONSTRUIR")]`):
  1. `Cards_HideNullIcons_UseSpriteFallback_WrapNamesAndFormatCurrency`
  2. `LockedCard_ShowsRequiredLevel_AndCannotBeSelectedForPurchase`
  3. `UnaffordableCard_IsVisuallyMarked_WithFormattedPrice`
  4. `CategoryTabs_RectMask2D_CloseButtonLastSibling_AndMobileLayouts`
  5. `SelectingFurnitureToPlace_CollapsesCatalogOverlay_SoPlacementZoneIsNotBlocked`

## Estado de Ejecución

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática de llaves**: `PASS` en `BuildUI.cs` y `QaCatalogoConstruirEditModeTests.cs`.
