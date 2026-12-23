# QA_TEXTO_GRANDE — Auditoría de Escala Tipográfica (`VDC_TextScale`)

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Alcance editable permitido**: `Assets/_Projet/Scripts/UI/UIFontHelper.cs`, `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs` (solo `SettingsTextScaleCard`), nueva prueba EditMode en `Assets/_Projet/Scripts/Core/Editor/QaTextoGrandeEditModeTests.cs`.
- **Reglas verificadas**: R22, R27, R28 (`R28.4`: tamaño mínimo 14-16 pt y nunca dividir tamaños de fuente por `canvas.scaleFactor`).

---

## 1. Resumen Ejecutivo

1. **Persistencia y reapertura**: `UIFontHelper.SetTextScale` (`Assets/_Projet/Scripts/UI/UIFontHelper.cs:40-50`) ya persistía `VDC_TextScale` (`1.0f` Normal / `1.18f` Grande, clamp `[1.0f, 1.35f]`) en `PlayerPrefs` y lo leía al reabrir el juego mediante `GetTextScale()` (`Assets/_Projet/Scripts/UI/UIFontHelper.cs:25-30`).
2. **Actualización en vivo en el restaurante**: Antes de esta intervención, cambiar Normal ↔ Grande en `SettingsTextScaleCard` (`Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs:568-606`) solo reconstruía la vista `Ajustes` del teléfono (`ShowAjustes()`), pero **no notificaba ni actualizaba** los `Text` ya instanciados en HUD, comandas, inventario, maestría, personal, resumen del día, tutorial o diálogos hasta reiniciar escena/juego.
3. **División por `canvas.scaleFactor` (R28.4)**: Verificado en todo `Assets/_Projet/Scripts/`: ningún script divide `fontSize` por `canvas.scaleFactor` (los usos de `scaleFactor` en `RestaurantHUDPresentation.cs`, `RecipeMasteryUI.cs`, `StaffMenuUI.cs`, `TutorialUI.cs`, `PhoneUIController.cs` son solo para posicionamiento/layout en unidades de referencia o `pixelsPerUnitMultiplier`).
4. **Recortes en `SettingsTextScaleCard` a 1280×720**: La tarjeta tenía altura fija `144` px y etiquetas con `preferredHeight = 24` y `VerticalOverflow.Truncate` heredado de `AddLabel`, lo que recortaba la segunda línea en modo Grande (`1.18x`).

---

## 2. Cambios Realizados (dentro del alcance permitido)

### `Assets/_Projet/Scripts/UI/UIFontHelper.cs`
- Agregado evento público `public static event Action<float> OnTextScaleChanged` (`L29`) para que cualquier controlador que necesite recalcular alturas de layout pueda suscribirse.
- Agregado registro débil `TrackedTextEntry` / `trackedTexts` (`L19-L24`), `RegisterScaledText(Text text, int baseSize, int minSize = 14)` (`L60-L82`) y `RefreshTrackedTexts()` (`L87-L107`).
- `ApplyCozyStyle` (`L154-L158`) y `ApplyModernStyle` (`L183-L187`) registran automáticamente el `baseSize` de cada `Text` cuando `fontSize > 0` (sin acumular multiplicadores).
- `SetTextScale(float scale)` (`L40-L50`) invoca `RefreshTrackedTexts()` y `OnTextScaleChanged?.Invoke(clamped)` tras guardar en `PlayerPrefs` (reutilizando `VDC_TextScale`, sin crear claves nuevas). En `BestFit`, si `resizeTextMaxSize > 0` y es menor que el nuevo tamaño escalado, amplía `resizeTextMaxSize` para no neutralizar Texto Grande.

### `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs` (solo `SettingsTextScaleCard`)
- `SettingsTextScaleCard` (`L568-L606`):
  - Altura de tarjeta ampliada a `168f` en modo Grande (`148f` en Normal).
  - `titleLabel` con `preferredHeight = isLargeText ? 32f : 26f`, `HorizontalWrapMode.Wrap`, `VerticalOverflow.Overflow`.
  - `TextScaleStatusLabel` con `preferredHeight = isLargeText ? 44f : 28f`, `HorizontalWrapMode.Wrap`, `VerticalOverflow.Overflow`.
  - `TextScaleButtonsRow` ampliada a `46f` en modo Grande (`42f` en Normal).

### `Assets/_Projet/Scripts/Core/Editor/QaTextoGrandeEditModeTests.cs` (NUEVO)
- 5 pruebas EditMode (`[Category("VDC_QA_TEXTO_GRANDE")]`):
  1. `PersistPreference_SurvivesSimulatedReopen_AndNeverDropsBelowNormal`
  2. `ScaleFontSize_NeverDividesByCanvasScaleFactor_R28`
  3. `SetTextScale_RefreshesLiveTrackedTexts_WithoutCompounding`
  4. `BestFitTrackedText_UpdatesMaxSize_WhenLargeTextEnabled`
  5. `SettingsTextScaleCard_At1280x720_LargeText_UsesWrapAndExpandedHeights`

---

## 3. Paneles del Restaurante que NO Respetan la Escala o Tienen Riesgo de Recorte a 1280×720 (Documentación sin editar)

| Panel / Sistema | Archivo y Línea | Hallazgo | Estado con el fix de `UIFontHelper` |
| :--- | :--- | :--- | :--- |
| **HUD — Reloj Día/Noche** | `Assets/_Projet/Scripts/UI/DayNightClockUI.cs:250` | `iconText.fontSize = 18;` asignado directo sin `UIFontHelper.ScaleFontSize(18)`. (`timeText` y `dayText` en `:276, :304` sí usan `ApplyCozyStyle`). | `timeText`/`dayText` ya actualizan en vivo; `iconText` sigue fijo en 18 pt. |
| **HUD — Barra superior / XP** | `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:270, 385-396` | `PlaceText(hud.xpText, 10, 45, levelWidth - 20, 16)` asigna caja de **16 px** de alto con `verticalOverflow = VerticalWrapMode.Truncate`. Con Texto Grande (`14 * 1.18 = 17` pt en PC; `18 * 1.18 = 21` pt en móvil) el texto de XP se recorta verticalmente. | Fuentes ya actualizan en vivo; falta ampliar alto de caja XP (`>= 22` px) o usar `Overflow` y re-layout al recibir `OnTextScaleChanged`. |
| **HUD — Tracker de Misiones** | `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:289, 305, 454-458` | `titleText` y `progressText` usan `VerticalOverflow.Truncate` en alturas fijas (`26` px y `35` px). `rewardToastText` fija `resizeTextMaxSize = 16`, limitando la escala si no se re-sincroniza. | `RefreshTrackedTexts()` ahora eleva `resizeTextMaxSize` en vivo, pero las cajas de `26` px y `35` px pueden truncar 2ª línea en Texto Grande. |
| **Comandas — Tablero y Notas** | `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs:443-447` | `tlText` usa `UIFontHelper.ScaleFontSize` pero tiene `VerticalOverflow.Truncate`; no se registra en `UIFontHelper` porque no usa `ApplyCozyStyle` sino asignación directa a `.fontSize`. | No se actualiza en vivo al cambiar en Ajustes hasta reabrir/reconstruir notas. |
| **Personal** | `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:430-448, 591-595, 687-691` | `cardUI.NameText` y `cardUI.StatusText` (`:430-448`) usan `fontSize` del prefab sin `ScaleFontSize` y `resizeTextForBestFit = true` con `resizeTextMaxSize = 15` / `14`, **ignorando Texto Grande**. `currentHelperNameText` (`:595`) y `selectionNameText` (`:691`) capan `resizeTextMaxSize` a `22` / `18` inicialmente. | Tarjetas de candidatos (`NameText`/`StatusText`) NO escalan ni al reabrir ni en vivo. |
| **Resumen del Día** | `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:281-286, 595-596` | `tomorrowObjectiveText` (`:281-286`) tiene `sizeDelta.y = 36f` y `VerticalOverflow.Truncate`; en Texto Grande (`15 * 1.18 = 18` pt), si envuelve a 2 líneas se corta la 2ª línea. Igual en `CreateStyledText` (`:596`). | Fuentes actualizan en vivo, pero falta ampliar altura (`>= 48` px) o `ContentSizeFitter` en `tomorrowObjectiveText`. |
| **Diálogos — Invitación Ayudante** | `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:212-239` | En la rama de modal serializado en escena (`OpenInviteModal`), `inviteTitleText`, `inviteBodyText` y botones solo aplican piso `>= 16` sin llamar a `UIFontHelper.ScaleFontSize` (solo el fallback `:661-733` usa `ApplyCozyStyle`). | Modal serializado en escena NO respeta Texto Grande ni al reabrir ni en vivo. |
| **Diálogos — Burbujas en Mundo** | `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs:32, 119` | Usa `TextMesh` en espacio de mundo con `textMesh.fontSize = baseFontSize` (`28`) sin consultar `UIFontHelper.GetTextScale()`. | Burbujas narrativas en mundo NO escalan con Texto Grande. |
| **Diálogos — Recuperación Servicio** | `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs:54` y `ServiceRecoveryOptionUI.cs:84, 171` | `optionDescFontSize = 13` (por debajo del mínimo 14 pt de R28.4 en modo Normal; en Texto Grande escala a 15 pt). | Actualiza en vivo vía `ApplyCozyStyle`, pero base debería ser `>= 14`. |
| **Maestría — Tooltip Candado** | `Assets/_Projet/Scripts/UI/RecipeLockTooltip.cs:93-99` | `label.fontSize = UIFontHelper.ScaleFontSize(14, 14)` asignado directo (no pasa por `ApplyCozyStyle`) dentro de burbuja fija `210x76` con `VerticalOverflow.Truncate`. | No actualiza en vivo si el tooltip ya existía, y en `1.35x` texto largo puede truncarse en `76` px de alto. |
| **Inventario y Tutorial** | `InventoryUI.cs`, `TutorialUI.cs` | Ambos usan `UIFontHelper.ApplyCozyStyle` con `fontSize >= 14` (`TutorialUI.cs:434` con `Wrap` en `instructionText`). | Ya actualizan en vivo gracias a `RefreshTrackedTexts()`. |

---

## 4. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática de llaves**: ejecutada en `UIFontHelper.cs`, `PhoneUIController.Apps.cs` y `QaTextoGrandeEditModeTests.cs`.
