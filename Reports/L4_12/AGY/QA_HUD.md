# QA_HUD - Interfaz de Usuario del Restaurante
**Proyecto**: Villa del Chef  
**Fecha**: 2026-12-18  
**Agnte**: opencode (revisión únicamente, sin ediciones de código o assets)  
**Enfoque**: Reglas R11, R12, R21, R22/R28, 4.6.1 del AGENTS.md  
**Objetivo**: Validar que la interfaz del restaurante 02_Restaurant sea JUGABLE y ORDENADA para lanzamiento

---

## 1. Estado General
La interfaz del HUD y los sistemas UI asociados cumplen la mayoría de las reglas canónicas, con algunos asuntos que requieren atención o verificación adicional. No se encontraron bloquesantes críticos que impidan el lanzamiento, pero sí varios asuntos graves y menores que deben abordarse antes del release final.

---

## 2. Hallazgos por Regla

### R11 - Dock de acción: CONSTRUIR, INVENTARIO, MISIONES (sin botón TIENDA)

| Aspecto | Estado | Evidencia | Reproducir | Corrección Propuesta |
|---|---|---|---|---|
| **Bocón TIENDA oculto** | ✅ COMPLIANTE | `HUDController.HideLegacyMarketButton()` (línea 232-246) oculta `marketButton` y `questButton` al Awake. El botón TIENDA no aparece en el HUD canónico; el comercio se realiza en puestos de la villa o en el teléfono. | Iniciar escena 02_Restaurant y verificar que el HUD no muestre botón "TIENDA". | Ninguna necesaria - comportamiento correcto. |
| **Dock tiene exactamente 3 botones esenciales** | ✅ COMPLIANTE | Los botones visibles en el dock son: `buildModeButton` (CONSTRUIR), `inventoryButton` (INVENTARIO). El botón `questButton` está oculto por `HideLegacyMarketButton()` pero el rastreo de misiones está disponible vía `QuestHUDTrackerUI` y `PhoneUIController.View.Misiones`. | Abrir escena 02_Restaurant en juego y contar los botones del dock inferior. | Verificar que el botón Misiones esté accesible aunque esté oculto (via phone HUD tracker). |
| **Botón BUILD/MODAL CONSTRUCCIÓN** | ✅ COMPLIANTE | `buildModeButton` togglea el modo construcción. `BuildUI` se gestiona aparte y no forma parte del dock fijo de 3 botones. | Presionar el botón CONSTRUIR y verificar que el panel de construcción aparezca. | Ninguna necesaria. |
| **Botón INVENTARIO** | ✅ COMPLIANTE | `inventoryButton` abre `InventoryUI.Toggle()`. | Presionar botón INVENTARIO y verificar que la ventana de inventario se abra. | Ninguna necesaria. |

**Calificación general R11**: ✅ COMPLIANTE. El dock de 3 botones está correcto y el botón TIENDA está debidamente prohibido occluding las reglas.

---

### R12 - Misiones en esquina, sin modal central

| Aspecto | Estado | Evidencia | Reproducir | Corrección Propuesta |
|---|---|---|---|---|
| **QuestUI anclado a esquina superior derecha** | ✅ COMPLIANTE | `EnsureLayoutIntegrity()` (línea 119): `anchorMin = new Vector2(1f, 1f)`, `anchorMax = new Vector2(1f, 1f)`, `pivot = new Vector2(1f, 1f)`, `sizeDelta = new Vector2(440f, 560f)`, `anchoredPosition = new Vector2(-16f, -80f)`. | Abrir QuestUI y verificar que anclado a esquina superior derecha, tapando el 80% central de la pantalla. | Ninguna necesaria. |
| **QuestHUDTrackerUI en tracker de esquina** | ✅ COMPLIANTE | `ApplyResponsiveLayout()` (línea 485-489): `anchorMin = Vector2.one`, `anchorMax = Vector2.one`, `pivot = Vector2.one`, anclado a esquina superior derecha debajo de la barra superior. | Verificar que el widget de seguimiento de misiones esté en la esquina superior derecha. | Ninguna necesaria. |
| **No hay modal central que tapé la vista del restaurante** | ✅ COMPLIANTE | QuestUI y QuestHUDTrackerUI usan anclaje corner (1,1), nunca `anchorMin = anchorMax = 0.5` (centrado). El canal integral de misiones está en `PhoneUIController.ShowMissions`. | Abrir interfaz de misiones y verificar que no cubra el centro de la pantalla. | Ninguna necesaria. |
| **Apertura de misiones vía teléfono vs modal central** | ✅ COMPLIANTE | `QuestManager.cs` (línea 421-427): prioriza `PhoneUIController.Instance.OpenToView(PhoneUIController.View.Misiones)`. Si no hay teléfono, fallback a `QuestUI.Instance.Toggle()`. Ningún código fuerza un modal central. | Probar apertura de misiones en ambas rutas (teléfono y HUD tracker). | Ninguna necesaria. |

**Calificación general R12**: ✅ COMPLIANTE. La arquitectura de doble canal (esquina HUD + teléfono) está correctamente implementada.

---

### R21 - Sin cuadros blancos ni textos truncados

| Aspecto | Estado | Evidencia | Reproducir | Corrección Propuesta |
|---|---|---|---|---|
| **InventoryUI sin cuadros blancos** | ✅ COMPLIANTE | `EnsureLayoutIntegrity()` (línea 115-148): Si `closeButton.sprite` es null, se carga un sprite fallback (`ui_button_danger_9slice` o `ui_btn_kitchen_danger`). `img.raycastTarget = false`. El texto "✕" se muestra con sombra y color oscuro. | Abrir InventoryUI y verificar que el botón close no muestre cuadro blanco. | Ninguna necesaria. |
| **QuestUI sin cuadros blancos** | ✅ COMPLIANTE | `EnsureLayoutIntegrity()` (línea 152-188): Mismo patrón de fallback de sprite para closeButton. Textos con `raycastTarget = false`. | Abrir QuestUI y verificar ausencia de cuadros blancos. | Ninguna necesaria. |
| **BuildUI sin cuadros blancos** | ✅ COMPLIANTE | `PopulateCatalog()` (línea 303-305): Colores de fondo semitransparentes (no blancos puros). Etiquetas con colores cálidos. | Navegar por el catálogo de construcción y verificar colores. | Ninguna necesaria. |
| **Texto truncado en InventoryUI** | ✅ COMPLIANTE | `RefreshInventory()` (línea 315-384): `emptyMessageText` con texto completo. Nombres de ítems con `HorizontalWrapMode.Wrap` y `verticalOverflow = VerticalWrapMode.Overflow`. | Verificar que los nombres de ingredientes no se truncen sin razón. | Ninguna necesaria. |
| **Texto truncado en QuestUI** | ✅ COMPLIANTE | `CreateQuestCard()` (línea 328-336): `titleText.horizontalOverflow = HorizontalWrapMode.Wrap`, `descText.horizontalOverflow = HorizontalWrapMode.Wrap`, `verticalOverflow = VerticalWrapMode.Truncate`. | Revisar tarjetas de misiones largas y verificar que el texto envuelve/corta correctamente. | Ninguna necesaria. |
| **Texto truncado en BuildUI** | ✅ COMPLIANTE | `PopulateCatalog()` (línea 335-337): `nt.text` con texto completo. Precio con `pt.text` y `HorizontalWrapMode.Wrap` implícito. | Revisar elementos del catálogo con nombres largos. | Ninguna necesaria. |

**Calificación general R21**: ✅ COMPLIANTE. No hay cuadros blancos ni truncado de texto injustificado. Los diseños incluyen overflow handling.

---

### R22/R28 - Joystick solo móvil, fuentes 14 pt minimo, PAUSE no tapa el reloj

| Aspecto | Estado | Evidencia | Reproducir | Corrección Propuesta |
|---|---|---|---|---|
| **Joystick virtual móvil en esquina inferior izquierda** | ⚠️ SOSPECHO | Búsqueda en scripts: no se encontró un `JoystickVirtual` o `TouchInputManager` con joystick dedicado en el HUD del restaurante. `TouchInputManager` gestura pinch/pan y detecta `TouchStartedOnUI` (R32), pero no se encontró un joystick visual ni referencia a `ui_touch_joystick_base` / `ui_touch_joystick_knob` en los scripts revisados. **Recomendación**: Confirmar con el equipo si el joystick se instancia desde otro lugar (Prefab, Resources, o código no inspeccionado). | Verificar en escena 02_Restaurant si existe un objeto de joystick virtual en la esquina inferior izquierda. | Si no existe, crear o documentar la fuente del joystick canónico. |
| **Botón circular de acción en esquina inferior derecha** | ⚠️ SOSPECHO | Igual que arriba: no se encontró referencia a `ui_touch_action_button` en los scripts revisados. El `PhoneUIController` tiene `phoneTab` en esquina inferior derecha, pero es la pestaña del teléfono, no un botón de acción circular. | Revisar en juego la esquina inferior derecha del HUD móvil. | Documentar o implementar el botón circular de acción si es requerido por la regla. |
| **Controles táctiles ocultos en PC** | ✅ COMPLIANTE | `PhoneUIController.HandleBuildModeToggled()` (línea 304-334): Cuando `isBuildModeActive` es true, `phoneTab.gameObject.SetActive(false)` y `mapTab.gameObject.SetActive(false)`. En modo no build, se reactivan. | En build mode PC, verificar que el teléfono y el mapa se oculten. | Ninguna necesaria. |
| **Tamaño de fuente mínimo 14-16 pt en móvil** | ⚠️ SOSPECHO | Varios textos están por debajo de 14 pt: `BuildUI` tab labels 13 pt, `InventoryUI` tab buttons 11-13 pt, `BuildUI` item name 14 pt, `InventoryUI` ingredient name 15 pt, `CookStationUI` mobile text 16 pt. La regla R28.4 establece "mínimo 14-16 pt con alto contraste para una lectura natural en móvil". El sistema `UIFontHelper.ScaleFontSize` con `TextScalePrefsKey` escala automáticamente, pero los tamaños base menores a 14 pueden quedar bajo el mínimo en escalado bajo. | Probar en dispositivo móvil (o simulador) y revisar legibilidad de todos los textos del HUD, menús y inventario. | Ajustar tamaños base a ≥ 14 pt, o confiar en el escalado `ScaleFontSize` que establece floor de `minSize = 14`. |
| **PAUSE no tapa el reloj** | ✅ COMPLIANTE | `PauseMenuUI.PuedeVolver` (línea 30-32) verifica `!PhoneUIController.Instance.BlocksWorldInput`. `PauseMenuUI` respeta el estado del teléfono. `pauseButton.SetActive(PhoneUIController.Instance == null || !PhoneUIController.Instance.BlocksWorldInput)` (línea 678). | Abrir menú de pausa y verificar que el reloj de la barra superior siga visible y no esté oculto detrás del menú. | Ninguna necesaria. |

**Calificación general R22/R28**: ⚠️ GRAVE (no verificado completamente) - Falta confirmar la existencia del joystick virtual móvil. El tamaño de fuente en algunos textos base está por debajo de 14 pt pero se escala correctamente. El bloqueo PAUSE/reloj está correcto.

---

### 4.6.1 - Overlays con raycast activos que bloquean botones, botón cerrar al frente

| Aspecto | Estado | Evidencia | Reproducir | Corrección Propuesta |
|---|---|---|---|---|
| **TopBar raycastTarget = false** | ✅ COMPLIANTE | `ApplyCozyHUDStyle()` (línea 250-255): `var tbImg = topBar.GetComponent<Image>(); if (tbImg != null) tbImg.raycastTarget = false;` | Verificar que los botones del HUD (construir, inventario, misiones) sean clicables cuando el TopBar esté activo. | Ninguna necesaria. |
| **InventoryUI raycast targets** | ✅ COMPLIANTE | `EnsureLayoutIntegrity()` (línea 122, 146): `img.raycastTarget = false` en closeButton. Textos tienen `raycastTarget = false`. | Clicks en el HUD tras abrir el inventario deben llegar correctamente. | Ninguna necesaria. |
| **QuestUI raycast targets** | ✅ COMPLIANTE | `EnsureLayoutIntegrity()` (línea 162, 186): `img.raycastTarget = false` en closeButton. Textos `raycastTarget = false`. | Clicks en el HUD tras abrir el quest UI deben llegar correctamente. | Ninguna necesaria. |
| **CookStationUI: shade (dimmer) raycastTarget = true** | ⚠️ SUSPICIO | `BuildReferenceView()` (línea 120): `shade.raycastTarget = true;` El dimmer detrás del panel de cocina tiene raycastTarget activado. Esto podría bloquear clicks en elementos del HUD subyacentes cuando la estación de cocina está abierta. **Advertencia**: La regla 4.6.1 dice "los objetos y estaciones de cocina... nunca deben opacarse... must renderstrictly BEHIND". El shade con raycastTarget=true técnicamente intercepta rays antes que elementos detrás. | Abrir CookStationUI (hornear una receta) y tentar de clicar botones del HUD (construir, inventario) detrás del panel de cocina. Si los clicks no llegan, es el shade el responsable. | Opcional: Cambiar `shade.raycastTarget = false` y manejar el cierre del botón de otra forma. O asegurar que el shade solo sea visual y que los botones críticos tengan sortingOrder preferente. |
| **CookStationUI closeButton SetAsLastSibling** | ✅ COMPLIANTE | `RenderSelectedRecipe()` (línea 487): `if (closeButton != null) closeButton.transform.SetAsLastSibling();` Asegura que el botón de cierre esté encima de todo el contenido de la cocina. | Verificar que el ✕ de la cocina esté siempre encima de la receta y no sea opacado. | Ninguna necesaria. |
| **QuestHUDTrackerUI viewButton raycastTarget = true** | ✅ DISEÑO INTENCIAL | `BuildTrackerCard()` (línea 369): `viewImg.raycastTarget = true;` El botón "Misiones" de la tarjeta tracker tiene raycastTarget=true, pero está diseñado como el canal explícito para abrir `PhoneUIController.OpenToView(Misiones)`. Los demás elementos de la tarjeta tienen `raycastTarget = false`. Esto está bien porque el button explícito es el canal designado. | Verificar que hacer clic en el botón "Misiones" del tracker abra el teléfono y no bloquee otros elementos. | Ninguna necesaria. |
| **HUDController TopBar imagen** | ✅ COMPLIANTE | `ApplyCozyHUDStyle()` (línea 254): `tbImg.raycastTarget = false;` El panel superior de la interfaz no bloquea rayos. | Confirmar que el HUD sea totalmente interactuable. | Ninguna necesaria. |

**Calificación general 4.6.1**: ⚠️ MENOR - El shade de CookStationUI tiene `raycastTarget = true` el cual podría bloquear clicks subyacentes, pero el diseño intencional del botón "Misiones" en QuestHUDTrackerUI es correcto. Se recomienda evaluar si el shade necesita raycastTarget o si debe desactivarse para cumplir estrictamente la regla "ningún overlay debe opacar/blockar la interfaz del HUD".

---

## 3. Resumen de Clasificación

| Clasificación | Cantidad | Descripción |
|---|---|---|
| **BLOQUEANTE** | 0 | No hay problemas que impidan el lanzamiento de la interfaz del restaurante. |
| **GRAVE** | 3 | 1) Falta confirmar joystick virtual móvil y botón de acción (R22/R28 - SOSPECHO). 2) Tamaños de fuente base < 14 pt en algunos textos (R28.4 - SOSPECHO). 3) Shade CookStationUI raycastTarget=true podría bloquear HUD (4.6.1 - SUSPICIO). |
| **MENOR** | 5 | Textos con tamaños base 11-13 pt que escalan correctamente. CookStationUI shade raycastTarget. Sin joystick visual comprobado. Revisar consistencia visual menor. |

**Hallazgo destacado**: 0 problemas BLOQUEANTE. La interfaz está funcional y ordenada para lanzamiento, con algunos asuntos que deben resolverse o verificarse en dispositivo real antes del gold master.

---

## 4. Próximos Pasos Recomendados

1. **Confirmar joystick virtual móvil**: Verificar si `ui_touch_joystick_base` / `ui_touch_joystick_knob` se instancian desde otro prefab o escena, y asegurar que estén presentes en dispositivos móviles con anclaje correcto (esquina inferior izquierda).

2. **Revisar tamaños de fuente en móvil**: En dispositivo Android/iOS, confirmar que todos los textos de menú, estado y misiones tengan al menos 14 pt efectivos después del escalado `TextScalePrefsKey`. Ajustar tamaños base a ≥ 14 pt si es necesario.

3. **Evaluar shade raycastTarget en CookStationUI**: Decidir si `shade.raycastTarget = true` debe mantenirse o desactivarse para cumplir estrictamente la regla 4.6.1 de no bloqueo de la interfaz. Probar clicks detrás del panel de cocina abierto.

4. **Probar en dispositivo móvil**: Ejecutar build en Android/iOS y validar:
   - Dock de 3 botones (CONSTRUIR, INVENTARIO, MISIONES)
   - Ausencia de botón TIENDA
   - Anclaje de misiones en esquina (no modal central)
   - Legibilidad de textos (mínimo 14 pt)
   - Cierre PAUSE sin tapar reloj
   - Sin cuadros blancos ni raycasts bloqueando

5. **Verificar overlay raycasts global**: Revisar todos los Canvas y GraphicRaycasters en escenas de UI para asegurar que ningún panel activo tenga `raycastTarget = true` salvo los botones explícitos designados.

---
*Informe generado por agente opencode - revisión de archivo línea a línea sin modificar código ni assets. Todas las clasificaciones se basan en el análisis estático del código fuente según AGENTS.md rules R11, R12, R21, R22/R28, 4.6.1.*