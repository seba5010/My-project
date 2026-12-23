# FIX_TEXTO_GRANDE_PANELES — Texto Grande en paneles del restaurante

- **Fecha**: 2026-12-22
- **Origen**: `Reports/L4_12/AGY/QA_TEXTO_GRANDE.md`, sección 3.
- **Alcance editado**: solo los 8 archivos autorizados en `Assets/_Projet/Scripts/UI/`.
- **Reglas**: R28.4 (mínimo 14 pt, sin dividir tamaños por `canvas.scaleFactor`), R27 (contratos uGUI).
- **Unity**: NO ejecutado en esta sesión (prohibición explícita). Verificación estática de código únicamente.

---

## 1. Resumen

Se aplicó `UIFontHelper.ScaleFontSize` / `RegisterScaledText` donde faltaba la escala o donde un tope de
`resizeTextMaxSize` neutralizaba Texto Grande, y se reemplazó `VerticalOverflow.Truncate` por `Overflow`
(o se amplió la altura) en las cajas donde el texto puede crecer. Ningún tamaño se divide por
`canvas.scaleFactor` ni por la escala de pantalla.

---

## 2. Cambios por archivo

### `Assets/_Projet/Scripts/UI/DayNightClockUI.cs`
- **:251-252** `iconText.fontSize = UIFontHelper.ScaleFontSize(18)` + `UIFontHelper.RegisterScaledText(iconText, 18)`.
  Antes era `18` fijo (el ícono sol/luna no seguía `VDC_TextScale` ni se refrescaba en vivo).

### `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs`
- **:279-280** Caja de XP: alto `16 → 20` (y `y 45 → 44`, cabe exacta en el pill de 64 px) y
  `hud.xpText.verticalOverflow = VerticalWrapMode.Overflow`.
  Antes `PlaceText(..., 16)` con `Truncate` recortaba el XP con Texto Grande.

### `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`
- **:290** `titleText.verticalOverflow = Overflow` (antes `Truncate` en caja de 26 px).
- **:307** `progressText.verticalOverflow = Overflow` (antes `Truncate` en caja de 35 px).
- **:459** `rewardToastText.resizeTextMaxSize = Mathf.Max(16, UIFontHelper.ScaleFontSize(MinFontSize))`
  (antes `16` fijo, lo que neutralizaba Texto Grande en el toast al construirse).

### `Assets/_Projet/Scripts/UI/StaffMenuUI.cs`
- **:431-435** Tarjetas de candidatos (`NameText`): tamaño base fijo `ScaleFontSize(15)`,
  `RegisterScaledText(...,15)` y `resizeTextMaxSize = ScaleFontSize(15)`.
  Se usa una base constante (no el `fontSize` actual) para no acumular multiplicadores.
- **:447-451** `StatusText`: base `14` registrada y `resizeTextMaxSize = ScaleFontSize(14)`.
- **:598** `currentHelperNameText.resizeTextMaxSize = ScaleFontSize(22)` (antes `22` fijo).
- **:694** `selectionNameText.resizeTextMaxSize = ScaleFontSize(18)` (antes `18` fijo).

### `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`
- **:283** `tomorrowRt.sizeDelta.y = 36 → 48`.
- **:287** `tomorrowObjectiveText.verticalOverflow = Overflow` (antes `Truncate`).
- **:598** Métricas (`CreateStatText`): `verticalOverflow = Overflow` (antes `Truncate`).

### `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs`
- **:54** `optionDescFontSize: 13 → 14` (mínimo legible de R28.4).

### `Assets/_Projet/Scripts/UI/ServiceRecoveryOptionUI.cs`
- **:84** y **:171** `ApplyCozyStyle(descriptionText, 13 → 14, ...)`.
  `ApplyCozyStyle` ya registra el texto, por lo que sigue refrescándose en vivo.

### `Assets/_Projet/Scripts/UI/RecipeLockTooltip.cs`
- **:109** `UIFontHelper.RegisterScaledText(label, 14, 14)` para que el tooltip ya construido
  se refresque al cambiar la escala.
- **:115** `label.verticalOverflow = Overflow` (antes `Truncate`).
- **:22, :54, :64-71** Nuevo `ResizeBubbleToFitText()`: el alto de la burbuja se calcula con
  `label.preferredHeight + 12` (mínimo 76 px) al configurar y al mostrar el tooltip,
  evitando el recorte del texto largo a `1.35x`.

---

## 3. Verificación estática de pruebas EditMode

Se hizo `grep` de tamaños exactos en `Assets/_Projet/Scripts/Core/Editor/`:

- `QuestTrackerEditModeTests`, `QaMaestriaUiEditModeTests`, `QaPersonalEditModeTests`,
  `DaySummaryUIEditModeTests`, `MobileLayoutEditModeTests`, `QaComandasEditModeTests`,
  `HUDRestosEditModeTests` y `MobilePassL403EditModeTests` usan aserciones `>= 14`
  (o miden textos creados por la propia prueba), no comparaciones exactas contra los
  valores modificados. No fue necesario actualizar ningún valor esperado.
- `QaTextoGrandeEditModeTests` usa textos propios y 16/15 como bases de ejemplo; no depende
  de los paneles editados.

---

## 4. Pendientes / observaciones

- `ServiceRecoveryPresenter.optionDescFontSize` sigue sin consumirse en `ServiceRecoveryOptionUI`
  (la descripción usa el literal `14`). Se dejó así por el alcance mínimo; el campo ahora también vale 14.
- `UIFontHelper.RefreshTrackedTexts()` solo eleva `resizeTextMaxSize`, nunca lo baja. Tras pasar de
  Texto Grande a Normal, un `BestFit` podría conservar el máximo alto. No se tocó `UIFontHelper.cs`
  (fuera del alcance de esta tarea).
- Unity EditMode/PlayMode: `NOT_RUN` (no se ejecutó Unity en esta sesión).
