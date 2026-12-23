# Auditoria HUD - Villa del Chef

**Fecha:** Mon Dec 21 2026  
**Agente:** L4_12/AGY  
**Reglas auditadas:** R11, R22/R28, 4.6.1  

---

## 1. Resumen Ejecutivo

Se auditó el HUD del restaurante (`HUDController.cs`, `RestaurantHUDPresentation.cs`, `PhoneUIController.cs`, `PauseMenuUI.cs`, `MobileTouchControlsUI.cs`, `UIFontHelper.cs`) contra las reglas específicadas. Se identificaron **1 incumplimiento crítico** y **4 elementos compatibles**.

---

## 2. Incumplimientos Detectados

### ❌ R11 - Dock debe tener solo CONSTRUIR, INVENTARIO, MISIONES

**Regla:** El dock del HUD debe contener exclusivamente los botones CONSTRUIR, INVENTARIO y MISIONES. Queda terminantemente prohibido botón TIENDA/ALMACÉN en el HUD canónico (el comercio se realiza en puestos de la villa o en el teléfono).

**Hallazgo actual:** El dock contiene actualmente **CONSTRUIR, ALMACÉN, INVENTARIO** con el botón MISIONES oculto permanentemente.

**Archivos y líneas no compatibles:**

| # | Archivo | Línea | Descripción |
|---|---------|-------|-------------|
| 1 | `Assets/_Projet/Scripts/UI/HUDController.cs` | 20 | Declaración `public Button storageButton` en header "Action Buttons" |
| 2 | `Assets/_Projet/Scripts/UI/HUDController.cs` | 81-84 | `storageButton.onClick` listener registrado; mantiene botón ALMACÉN activo |
| 3 | `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` | 74 | `ReparentButton(hud.buildModeButton, actionDock)` — CONSTRUIR en dock |
| 4 | `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` | 75 | `ReparentButton(hud.storageButton, actionDock)` — ALMACÉN en dock (NO debería estar) |
| 5 | `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` | 76 | `ReparentButton(hud.inventoryButton, actionDock)` — INVENTARIO en dock |
| 6 | `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` | 173 | `hud.marketButton.gameObject.SetActive(false)` — botón TIENDA oculto (correcto) |
| 7 | `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` | 177 | `hud.questButton.gameObject.SetActive(false)` — MISIONES oculto (INCORRECTO, debería verse) |

**Corrección requerida:**
- Eliminar `storageButton` del dock (botón ALMACÉN redundante en HUD canónico)
- Hacer visible el `questButton` en el dock (MISIONES, no oculto permanentemente)
- El comercio canónico ocurre en `PhoneUIController.ShowShop` y puestos de la villa (`MarketUI`, `NPC_Merchant`), no en botón HUD

---

### ✅ R22/R28 - Pestana teléfono sin solaparse; PAUSA sin solaparse con reloj

**Estado:** **COMPATIBLE**

**Análisis:**
- `RestaurantHUDPresentation.ApplyLayout()` línea 135: `phoneTabReserve = 250f * canvas.scaleFactor` — reserva para pestaña teléfono calculada
- `RestaurantHUDPresentation.ApplyLayout()` línea 192: `dockWidth = Min(460f, Max(0f, width - margin * 2 - phoneTabReserve))` — ancho del dock descuenta la reserva
- `RestaurantHUDPresentation.ApplyLayout()` línea 168-169: `pauseReserve = 116f * scaleFactor` y `clockX = width - margin - pauseReserve - clockWidth` — reloj posicionado a la izquierda del reserva de PAUSA
- `PhoneUIController.ApplySafeArea()` líneas 470-496: posición de pestaña teléfono considerada en `safeArea` con márgenes laterales

**Conclusión:** El diseño responsive contempla reservas explícitas para ambos elementos, evitando solapamientos en cualquier relación de aspecto.

---

### ✅ R28 - Joystick y botón de acción solo en móvil, ocultos en PC

**Estado:** **COMPATIBLE**

**Análisis:**
- `MobileTouchControlsUI.IsMobilePlatform()` línea 50-59: retorna `false` para `UNITY_STANDALONE`, `UNITY_STANDALONE_WIN`, etc.
- `MobileTouchControlsUI.Awake()` líneas 76-80: `if (!IsMobilePlatform()) { gameObject.SetActive(false); return; }` — desactiva inmediatamente en PC
- `MobileTouchControlsUI.EnsureInstalled()` líneas 97-104: `if (!IsMobilePlatform()) { HideInstalledControls(); return null; }` — oculta controles instalados en PC
- `MobileTouchControlsUI.HideInstalledControls()` líneas 145-159: bucle que oculta cualquier instancia encontrada

**Conclusión:** En entornos de escritorio (PC), el componente y sus GameObjects quedan totalmente desactivados, sin visibles controles táctiles.

---

### ✅ Font sizes - mínimos 14-16 en móvil sin dividir por escala

**Estado:** **COMPATIBLE**

**Análisis:**
- `UIFontHelper.Style()` líneas 380-398: `fontMultiplier = IsMobilePlatform() ? 1.25f : 1.0f; size = Max(14, Round(pixels * fontMultiplier))` — en móvil aumenta tamaño (1.25x), nunca divide; piso mínimo 14
- `UIFontHelper.ScaleFontSize()` líneas 55-62: usa `GetTextScale()` de PlayerPrefs (mínimo 1.0), asegura `Mathf.Max(baseSize, Max(floor, scaled))` con `floor = Min(baseSize, minSize=14)`
- Tamaños aplicados en HUD: coinsText 17px, levelText 15px, reputationText 16px, xpText 14px — todos ≥ 14
- En móvil efectivo: 17×1.25≈21, 15×1.25≈19, 16×1.25≈20, 14×1.25≈17 — todos por encima del mínimo 14-16
- Los tamaños de fuente no se dividen por `canvas.scaleFactor` — se establecen en píxeles directamente

**Conclusión:** Las reglas de tamaño tipográfico se respetan; las fuentes son legibles en móvil y no dependen del factor de escala para su legibilidad.

---

### ✅ 4.6.1 - Canvas superiores desactivados por defecto si tienen raycastTarget

**Estado:** **COMPATIBLE**

**Análisis (R4.6.1 AGENTS.md):**
- **Regla:** "Todo Canvas o panel raíz con `sortingOrder` superior al HUD que posea un fondo semitransparente o `Image` con `raycastTarget = true` **DEBE estar desactivado (`SetActive(false)`) por defecto** mientras el panel no esté en uso."

**Verificación de componentes:**

| Componente | sortingOrder | raycastTarget | Estado | Comentario |
|------------|-------------|---------------|--------|------------|
| HUD TopBar | Variable | `false` (ApplyCozyHUDStyle línea 254) | ✅ OK | `tbImg.raycastTarget = false` |
| Notification Banner | 950 | `false` (EnsureNotificationBanner líneas 460, 475) | ✅ OK | `bg.raycastTarget = false`, `notificationText.raycastTarget = false` |
| Quest Tracker Card | Variable | `false` (BuildTrackerCard línea 215, 226) | ✅ OK | `bg.raycastTarget = false` |
| Action Buttons | Variable | TargetGraphic `true`, hijos `false` (SetupButton líneas 191-211) | ✅ OK | `button.targetGraphic.raycastTarget = true`, pero `foreach g in children: g.raycastTarget = false` |
| Pause Menu Blocker | 5000 | `true` (solo cuando está abierto) | ✅ OK | `modalRoot.SetActive(false)` por defecto; solo activo cuando el jugador pulsa Pause |
| Phone UI Canvas | Variable | Gestionado por EventSystem | ✅ OK | Solo activo cuando el teléfono está abierto; raycasts canalizados correctamente |

**Conclusión:** Todos los canvas/paneles superiores que tienen `raycastTarget = true` están desactivados (`SetActive(false)`) por defecto y solo se activan cuando están en uso activo. Ningún bloqueador fantasma permanece activo tapando el HUD.

---

## 3. Hallazgos Adicionales (Sin Incumplimiento)

- **R14/R22:** Tracker de misiones flotante en esquina superior derecha (QHUDTrackerUI) está anclado correctamente `anchorMin=anchorMax=pivot=(1,1)` esquina superior derecha, nunca centra la pantalla.
- **Joystick/Action button:** En PC, `MobileTouchControlsUI` desactiva el GameObject completo en Awake; no hay visibles controles táctiles en escritorio.
- **Phone tab:** Reserva de 250px + margen se calcula dinámicamente por `canvas.scaleFactor` para evitar solapamiento con el dock inferior.

---

## 4. Recomendaciones

1. **Corregir R11:** Reestructurar el dock para que tenga únicamente botones CONSTRUIR, INVENTARIO y MISIONES. Eliminar `storageButton` del dock y hacer visible `questButton` en la disposición móvil/PC.
2. **Verificar QA:** Ejecutar `HUDRestosEditModeTests.cs` y `PhoneHUDVerificationEditModeTests.cs` para validar la disposición responsive en múltiples resoluciones.
3. **Mantener:** Los actuales controles de raycastTarget, tamaños de fuente y disposiciones móviles están correctos y no requieren cambios.

---
*Informe generado por agente de auditoría L4_12/AGY. Reglas fuente: AGENTS.md (Villa del Chef proyecto).*