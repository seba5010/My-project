# PANTALLAS_ANDROID — Informe de Auditoría y Correcciones

## 1. Alcance y Restricciones
- **Proyecto**: Villa del Chef (`Assets/_Projet/Scripts`, excluyendo `Editor`, `Town` y `Vicuna`).
- **Restricciones respetadas**: Sin ejecución de Unity, sin cambios en arte/escenas/`SaveData`/economía/`AudioManager`, sin comandos Git destructivos ni commits.

## 2. Hallazgos y Correcciones

### (1) `CanvasScaler` en Canvas creados por código (ScreenSpace)
Se auditaron todos los `Canvas` creados por código en restaurante, intro y menú:

| Archivo | Canvas | Estado previo | Corrección aplicada |
|---|---|---|---|
| `Assets/_Projet/Scripts/Core/BootManager.cs` | `BootErrorCanvas` | Tenía `CanvasScaler` sin configurar (quedaba en `ConstantPixelSize`) | Configurado a `ScaleWithScreenSize`, `1920x1080`, `MatchWidthOrHeight = 0.5f` |
| `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs` | `CityAccessWarning` | Se creaba `typeof(Canvas)` sin `CanvasScaler` | Agregado `CanvasScaler` con `ScaleWithScreenSize`, `1920x1080`, `MatchWidthOrHeight = 0.5f` |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs` | `MainCanvas` (fallback) | `ScaleWithScreenSize` con `1080x1920` sin `screenMatchMode`/`matchWidthOrHeight` | Alineado con `ModalOverlay_Canvas`: `1920x1080`, `MatchWidthOrHeight = 0.5f` |
| `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` | `PauseCanvas` | `ScaleWithScreenSize`, `1920x1080`, `0.5f` | OK |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | `PhoneCanvas_Root` | `ScaleWithScreenSize`, `1920x1080`, `0.5f` | OK |
| `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs` | `OrderBoardCanvas` | `ScaleWithScreenSize`, `1920x1080`, `0.5f` | OK |
| `Assets/_Projet/Scripts/UI/UIFontHelper.cs` | `ModalOverlay_Canvas` | `ScaleWithScreenSize`, `1920x1080`, `0.5f` | OK |
| `Assets/_Projet/Scripts/Narrative/V8/V8ConversationBubbleUI.cs` | `V8ConversationBubbleUI` | `ScaleWithScreenSize`, `1920x1080`, `0.5f` | OK |
| `Assets/_Projet/Scripts/UI/HUDController.cs` | `HUDNotificationCanvas` | `ScaleWithScreenSize`, `1280x720`, `0.5f` | OK |
| `Assets/_Projet/Scripts/Workers/WorkerSupplyMonitor.cs` | `WorkerSupplyCanvas` | `ScaleWithScreenSize`, `1280x720`, `0.5f` | OK |
| `Assets/_Projet/Scripts/Discovery/RecipeExperimentUI.cs` | `RecipeExperimentCanvas` | `ScaleWithScreenSize`, `1350x727`, `0.5f` | OK |
| `Assets/_Projet/Scripts/UI/KitchenEquipmentView.cs` | `KitchenEquipment` | `ScaleWithScreenSize`, `1350x727`, `0.5f` | OK |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | `CookingReferenceOverlay` | `ScaleWithScreenSize`, `1350x727`, `0.5f` en creación (`ConstantPixelSize` intencional en `LayoutMobileView` vertical) | OK |
| `Assets/_Projet/Scripts/UI/FloatingTextManager.cs` | `WorldFloatingCanvas` | `RenderMode.WorldSpace` (`dynamicPixelsPerUnit = 16`) | N/A (WorldSpace) |
| `Assets/_Projet/Scripts/UI/KitchenStationView.cs` | `StationActionBubbles` | `RenderMode.WorldSpace` | N/A (WorldSpace) |

### (2) `SafeAreaFitter` en HUD, Teléfono, Joystick y Botón de Acción (19.5:9 y 20:9)
- **`SafeAreaFitter.cs`**: Se expuso el método `public void ApplySafeArea(Rect safeArea, int screenWidth, int screenHeight)` manteniendo el comportamiento en tiempo de ejecución y permitiendo pruebas deterministas de simulación sin depender de `Screen.*`.
- **`MobileTouchControlsUI.cs`**: Instala joystick (`JoystickBase`) y botón de acción (`MobileActionButton`) dentro de `SafeAreaContainer` (con `SafeAreaFitter`) o añade `SafeAreaFitter` al root si no existe contenedor seguro.
- **`PhoneUIController.cs`**: `ApplySafeArea()` calcula `right` y `bottom` desde `Screen.safeArea` y escala el chasis (`fit`) y `phoneTab` (`tabFit`) dentro del área segura.
- **`PauseMenuUI.cs`**: `PauseButton` vive dentro de `PauseSafeArea` con `SafeAreaFitter`.

### (3) Tablets 4:3 y Regla R28 (`AGENTS.md`)
- **`RestaurantHUDPresentation.cs`**: En `ApplyLayoutForSize`, `stacked` se activa cuando `width < 1100f || width < height || (isMobile && width < minSingleRowWidth)`, reservando espacio para `PauseMenuUI.PauseReservePixels(scale)`, `leftReserve` (joystick) y `phoneTabReserve` (`250f * scale`), manteniendo el dock móvil de 3 botones en fila única de `56px` sin solaparse con `phoneTab`, reloj ni pausa.
- **`MainMenuVisualController.cs`**: Ajusta escala con `MenuFitScale()` y `MainMenuController.ClampPanelToParent(menuButtonsPanel, 24f, 100f)` para no salirse en 4:3 ni en relaciones anchas.
- Cobertura existente verificada en `Assets/_Projet/Scripts/Core/Editor/HudAspectRatioSafeAreaEditModeTests.cs` (casos `19.5:9`, `20:9` y `4:3` tablet landscape/portrait).

## 3. Prueba EditMode Agregada
- `Assets/_Projet/Scripts/Core/Editor/PantallasAndroidEditModeTests.cs` (`[Category("PANTALLAS_ANDROID")]`):
  - `ProgrammaticCanvasScalers_InRestaurantIntroMenu_UseScaleWithScreenSize`: audita el código fuente de `Assets/_Projet/Scripts` (sin `Editor`, `Town` ni `Vicuna`) verificando que todo `CanvasScaler` no-`WorldSpace` creado por código configure `ScaleMode.ScaleWithScreenSize`.
  - `SafeAreaFitter_Simulated19_5_By_9_LandscapeAndPortrait_SetsNormalizedAnchors`: valida anclas normalizadas en `2340x1080` y `1080x2340` con notch y barra de gestos.
  - `SafeAreaFitter_Simulated4_3_Tablet_SetsNormalizedAnchors_AndGuardsZeroScreen`: valida `2048x1536`, `1536x2048` y guardia contra `0x0`.

## 4. Verificación de Compilación (`precompila.py`)
Comando ejecutado: `python "Reports/Dispatch/precompila.py"`
Resultado:
- `Assembly-CSharp`: `0 errores (6 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (102 archivos nuevos)`
- `Jugador-PC`: `0 errores (6 archivos nuevos)`
- `Jugador-Android`: `0 errores (6 archivos nuevos)`
