# Informe PASEO_247 — Correcciones de Paseo por Vicuña (`Ciudad_Base`)

## Resumen de cambios

1. **Cuadro rojo al centro (`CraftingUI`, `CropSelectionUI`, `ExpansionUI`, `InventoryUI`, `MarketUI`, `QuestUI`, `VendorUI`)**
   - `EnsureLayoutIntegrity()` en `CraftingUI.cs`, `ExpansionUI.cs`, `InventoryUI.cs`, `MarketUI.cs`, `QuestUI.cs` y `VendorUI.cs` ahora exige `panelRoot != null` (si falta, oculta `closeButton` y retorna sin crear `CloseBtn` suelto).
   - Solo crea `CloseBtn` cuando el panel está abierto (`activeInHierarchy`), y desactiva el `Image` si `sprite == null` (R27) en las 7 ventanas.
   - En `ExpansionUI.Awake()` solo se llama `EnsureLayoutIntegrity()` si `panelRoot != null`; en `ExpansionUI.Open()` y `QuestUI.Open()` se activa el panel antes de `EnsureLayoutIntegrity()`.

2. **HUD completo en `Ciudad_Base` (`RestaurantBootstrap.cs`, `HUDController.cs`, `RestaurantHUDPresentation.cs`, `PauseMenuUI.cs`)**
   - `RestaurantBootstrap.EnsureCoreManagers()` invoca `EnsureHUDIfMissing()` cuando no existe `HUDController` en escena (sin duplicarlo en `02_Restaurant`).
   - `HUDController.Start()` y `RestaurantHUDPresentation` detectan `RestaurantBootstrap.IsCityScene()` para ocultar `openCloseButton`, `staffButton` y `masteryButton` (y evitar crear los botones de respaldo en ciudad).
   - `PauseMenuUI` usa `CiudadSecciones.EsEscenaCiudad(scene.name)` en `TryCreateForScene` y `TieneAtajoRestaurante`, habilitando el botón `PAUSA` y el atajo en `Ciudad_Base` igual que en `05_Vicuna`.

3. **Ruta directa en `GuiaCiudad.cs`**
   - Corregida `PuertaMundo` de `VIC-021` (Banco Patito) a `(75f, -5.5f)` sobre la vereda de Chacabuco.
   - `CalcularRuta` detecta tanto coincidencia de arista como misma vereda sin cruzar `ManzanasBloqueadas` (`sameSidewalk`), conectando directo sin rodear por San Martín ni cruzar edificios.
   - Mantenida la conexión de cada punto virtual con ambos extremos de su arista usando costo real hasta cada uno.

4. **Letrero de la guía legible (`GuiaCiudad.cs`, `GuiaCiudadMundoVisual.cs`)**
   - Agregado `GuiaCiudad.NombreCorto` para mostrar el nombre sin dirección de calle (p. ej. `"Banco Patito"`).
   - `GuiaCiudadMundoVisual` reemplaza el óvalo oscuro por una tarjeta crema 9-slice (`ui_parchment_9slice` / `ui_wood_panel_9slice`, `Image.Type.Sliced`, `380x56`), texto oscuro contrastado `>= 16` pt y botón de cerrar `>= 44` px (`48` px en móvil) con sprite válido.

5. **Fachadas sin espejar (`PlazaCompositionBuilder.VicunaCity2026.cs`)**
   - Eliminado el `flip` en `Paint(...)` de fachadas (líneas ~3111 y ~3434) y fijado `sr.flipX = false` en `PlaceElevation` (línea ~3992). Los árboles conservan su posibilidad de espejarse.

6. **Tutorial desactivado en ciudad (`TutorialUI.cs`, `RestaurantBootstrap.cs`, `QaLaunchOptions.cs`)**
   - `RestaurantBootstrap.EnsureTutorialUI()` retorna de inmediato si `IsCityScene()`.
   - `TutorialUI.IsPanelShowing` y `TutorialUI.RefreshTutorialPresentation()` fuerzan ocultamiento en `05_Vicuna` y `Ciudad_Base`.
   - `QaLaunchOptions.QaCiudadSecciones` marca `tutorialCompleted = true` en guardado/preferencias y llama `SkipTutorial()`.

7. **Mapa del teléfono (`PhoneUIController.Mapa.cs`)**
   - Categorías unificadas en una sola fila horizontal deslizable (`CreateScrollableMapFilterRow`) con tarjetas crema y texto oscuro de `14` pt.
   - Alto del visor del mapa calculado dinámicamente (`>= 54%` del alto útil del teléfono).
   - Nombres de calles priorizados (`Priority`) con detección de colisión de rectángulos en `UpdateStreetLabelVisibility()` para evitar superposiciones.
   - Agrupación de marcadores cercanos ajustada para zoom alejado (`clusterRadiusNorm = 0.065f / zoom` cuando `zoom < 2.2f`), manteniendo los 47 pines individuales al acercar (`zoom = 3.0f`).

8. **Letreros de calle y mobiliario urbano (`PlazaCompositionBuilder.VicunaCity2026.cs`)**
   - Ajustada `ResolveStreetSignPosition` y agregada `DeduplicateAndSeparateStreetFurniture` para dejar un solo cartel por esquina (combinando marcadores) y separar todo mueble urbano a `>= 1.55` casillas entre sí y `>= 2.6` casillas respecto a `Landmark_Torre_Bauer` sin moverla.

9. **Carga de sección inicial S14 bajo pantalla de carga (`CiudadSeccionLoader.cs`)**
   - `CiudadSeccionLoader.Start()` muestra `CiudadLoadingOverlay` (`sortingOrder = 9999`, `Cargando Vicuña...`) mientras carga la sección inicial (`S14`) antes de liberar el borde y mostrar la ciudad.

## Pruebas agregadas / actualizadas

- `GuiaCiudadEditModeTests.cs`: `RestauranteABancoPatito_DirectoPorVereda_SinRetrocederAlOeste`, `VeinteParesAlAzar_LargoDentroDeCotaManhattan`.
- `CiudadFachadas243EditModeTests.cs`: `FachadasSinEspejo`, `LetrerosYMueblesSinEncimar_Y_TorreBauerIntacta`.
- `CiudadHudEditModeTests.cs` (nuevo): `VentanasSinPanelOCerradas_NoCreanBotonCierreNiImageNull_R27`, `HudCiudad_BarraSuperiorSinDuplicar_YSinBotonesDeRestaurante`, `LetreroGuia_TarjetaLegible_SinDireccion_YCierre44Px`, `TutorialUI_NuncaSeMuestraEnCiudad`.

## Riesgos y pendientes

- **Sin compilación ni ejecución en Unity en esta sesión**: por prohibición de consola y Unity, la compilación C#, el re-horneado `BuildVicunaCity2026Batch()`, `CiudadSeccionesBuilder.GenerarSeccionesBatch()` y las corridas EditMode/PlayMode quedan pendientes.
- **Re-horneado requerido**: los cambios de fachadas sin espejar y separación de letreros/muebles en `PlazaCompositionBuilder.VicunaCity2026.cs` requieren ejecutar `BuildVicunaCity2026Batch()` y luego `GenerarSeccionesBatch()` para actualizar `05_Vicuna.unity` y las 16 escenas `Ciudad_S*.unity`.
- **Resolución de `HUDController` en `Ciudad_Base`**: si la escena ya tuviera un `DayNightClockUI` huérfano antes de `RestaurantBootstrap.Start()`, `DayNightClockUI.EnsureCorrectParent()` lo moverá dentro de `TopBar` al habilitarse; verificar visualmente en la primera corrida.
