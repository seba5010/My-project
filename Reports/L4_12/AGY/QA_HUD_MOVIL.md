# QA_HUD_MOVIL — Auditoría HUD del Restaurante y Teléfono (Móvil 2400x1080, 1280x720 y PC)

**Fecha:** 2026-12-22  
**Agente:** Antigravity (Gemini Hydrogen Medium)  
**Alcance:** Revisión de `HUDController.cs` y `PhoneUIController.cs` (con verificación de lectura sobre `RestaurantHUDPresentation.cs`, `PauseMenuUI.cs`, `DayNightClockUI.cs`, `MobileTouchControlsUI.cs`, `UIFontHelper.cs`, `CityAccessConfig.cs`, `PhoneUIController.Mapa.cs` y suites EditMode). Sin ejecutar Unity ni comandos `git`.

---

## 1. Hallazgos por Criterio (`archivo:linea`)

### 1.1 Dock de acciones sin botón `TIENDA` (R11) — CONFORME
- `Assets/_Projet/Scripts/UI/HUDController.cs:68,123,234-247`: `HideLegacyMarketButton()` desactiva `marketButton` (`marketButton.gameObject.SetActive(false)`) y `questButton` (`questButton.gameObject.SetActive(false)`), ejecutándose tanto en `Awake()` como en `Start()`.
- `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:75-85,163-168`: `RestaurantActionDock` solo agrupa `buildModeButton`, `storageButton` (si no es nulo) e `inventoryButton`, manteniendo `marketButton` y `questButton` desactivados (en concordancia con `FIX_PASS83`/`FIX_PASS84`).

### 1.2 Pestaña del teléfono abajo a la derecha nunca tapada (R11) — CONFORME
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:830-831,1019`: `PhoneTab` (`215x62`) se ancla en la esquina inferior derecha (`(-24f, 22f)`) dentro de `PhoneCanvas_Root` (`sortingOrder = 850`, superior al HUD en `100`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:465-497`: `ApplySafeArea()` ajusta `phoneTab.anchoredPosition = new Vector2(-24f - right, 22f + bottom)` y reserva `phoneBottom >= 110f` para que el chasis del teléfono (`SlidingSmartphone`) quede por encima de `PhoneTab`.
- `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:135,175-199`: En móvil (`2400x1080` y `1280x720`), `phoneTabReserve = 250f * canvas.scaleFactor` reserva el margen derecho para `PhoneTab` y centra `RestaurantActionDock` en `isMobile` sin invadir la esquina inferior derecha.
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:294-298`: El botón de acción táctil se ubica en `(-46f, 100f)`, por encima de `PhoneTab` (`y: 22..84`).

### 1.3 Botón `PAUSA` sin solaparse con el reloj (R28) — CONFORME
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:23-27`: `PauseReservePixels` reserva `(104f + 16f) * scale`.
- `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:142,160`: `LayoutClock(clockX, 8, clockWidth)` calcula `clockX = width - margin - pauseReserve - clockWidth`, evitando cualquier solapamiento con `PAUSA` tanto en `2400x1080` y `1280x720` como en PC.
- `Assets/_Projet/Scripts/UI/HUDController.cs:185-202`: Instala/sincroniza `DayNightClockUI` dentro de `TopBar` y cede el layout a `RestaurantHUDPresentation`.

### 1.4 Joystick y botón de acción solo en táctil y ocultos en PC (R28) — CONFORME
- `Assets/_Projet/Scripts/UI/HUDController.cs:216-217`: `MobileTouchControlsUI.EnsureInstalled(mainCanvas)`.
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:50-58,76-78,99-115`: `IsMobilePlatform()` valida `Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld`; en PC, tanto `Awake()` como `EnsureInstalled()` mantienen los controles táctiles desactivados (`SetActive(false)`).

### 1.5 Fuentes no divididas por escala y mínimo 14 pt (R28) — CONFORME
- `Assets/_Projet/Scripts/UI/UIFontHelper.cs:55-62`: `ScaleFontSize(baseSize, minSize = 14)` nunca divide por el factor de escala y garantiza `Mathf.Max(baseSize, Mathf.Max(floor, scaled))`.
- `Assets/_Projet/Scripts/UI/HUDController.cs:259-262,478,629,679,724,772`: Todos los textos usan tamaños entre `14` y `17 pt` mediante `UIFontHelper.ApplyCozyStyle`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:870,1702,2150,2171,3553,3574`: `AddLabel` y `AddFullText` aplican `UIFontHelper.ScaleFontSize(Mathf.Max(15, size), 15)`, y las asignaciones directas (`phoneTabText = 20`, `label = 14`, `nameTxt = 15`, `priceTxt = 15`) cumplen el mínimo de `14 pt`.

### 1.6 Canvas o fondos con `raycastTarget` activos que bloqueen el HUD (4.6.1) — CONFORME
- `Assets/_Projet/Scripts/UI/HUDController.cs:253,468,483,633,683,728,779`: `TopBar`, `notificationPanel` (`HUDNotificationBanner`) y todas las etiquetas de botones mantienen `raycastTarget = false`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:733-748,816-825,895-900,973,990`: `shopShade` permanece `SetActive(false)` salvo cuando `currentView == View.Tienda && panelGroup.blocksRaycasts && panel.gameObject.activeInHierarchy`; `SlidingSmartphone` permanece `SetActive(false)` cuando está cerrado con `panelGroup.blocksRaycasts = false`; y las etiquetas, badges, notch, toast y marco (`AuthoredBezel`) tienen `raycastTarget = false`.

### 1.7 Textos del teléfono que mencionan la ciudad o el mapa con `CityAccessConfig` bloqueada — BUG CORREGIDO
- **Verificado sin cambios requeridos (preservado):**
  - `Assets/_Projet/Scripts/UI/PhoneUIController.cs:213-250,316-328,794-797`: `mapTab` mantiene intacto el filtro `VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _)`.
  - `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1295`: La baldosa `"Mapa"` en `Row1_Apps` de `ShowHome()` se preserva porque `PhoneLauncherHomeEditModeTests.ShowHome_Renders16UniformTiles_In4x4Order_AndRespectsR27NullSpriteGuard` exige exactamente 16 baldosas en 4x4 incluyendo `Tile_Mapa`, y `ShowMapa()` en `PhoneUIController.Mapa.cs:156-168` ya muestra el mensaje neutro `"El mapa de la ciudad estará disponible próximamente."` cuando `CityAccessConfig` bloquea la ciudad.
- **Hallazgos reales corregidos en `Assets/_Projet/Scripts/UI/PhoneUIController.cs`:**
  1. `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2917-2924` (subpestaña `Amigos` en `ShowChat`): mostraba ubicaciones urbanas (`"Plaza Central"`, `"Avenida Las Delicias"`, `"Puesto de Verduras"`, `"Taller de la Villa"`, `"Puesto de Carnes"`, `"Muelle Local"`, `"Panadería de la Villa"`) aun cuando `CityAccessConfig.IsCityAccessAllowed(out _)` devolvía `false`.
  2. `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3014-3015` (`ShowContactDefaultGreeting` para `"bruno"`): mencionaba `"en el puesto"` y `"en la ciudad"` aun con la ciudad bloqueada.
  3. `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3031` (`ShowContactDefaultGreeting` rama `else`): mencionaba `"La Plaza Gabriela Mistral"` aun con la ciudad bloqueada.

---

## 2. Correcciones Aplicadas

- **`Assets/_Projet/Scripts/UI/PhoneUIController.cs`**:
  - En `ShowChat()` (directorio `Amigos`), se evalúa `VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _)` para mostrar ubicaciones compatibles con el lanzamiento en restaurante (`"Restaurante y Jardín"`, `"Villa del Chef"`, `"Tienda Online"`, `"Taller de Carpintería"`, `"Envío de Mariscos"`, `"Panadería Artesanal"`) cuando la ciudad está bloqueada, manteniendo los textos urbanos originales cuando está abierta.
  - En `ShowContactDefaultGreeting()`, se evalúa `CityAccessConfig.IsCityAccessAllowed(out _)` para adaptar los saludos de respaldo de `"bruno"` (`"listos en la tienda"` / `"va a hacer historia"`) y de la rama `else` (`"El restaurante se llena de vida con el aroma de tus recetas."`) cuando la ciudad está bloqueada.
- **`Assets/_Projet/Scripts/UI/HUDController.cs`**: Sin modificaciones (todos los puntos auditados resultaron conformes).

---

## 3. Verificación

- Unity EditMode/PlayMode: **NOT_RUN** (prohibición explícita de ejecutar Unity en esta sesión).
- Se verificó por lectura estática que no se modificó `mapTab`, `PhoneUIController.Mapa.cs`, `PhoneUIController.RecipeBook.cs`, `SaveData`, fórmulas, escenas ni arte.
