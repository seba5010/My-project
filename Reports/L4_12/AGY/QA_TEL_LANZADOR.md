# QA_TEL_LANZADOR — Auditoría del Lanzador del Teléfono y App Milagros

**Fecha:** 2026-12-22  
**Alcance permitido de edición:** `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs`, `Assets/_Projet/Scripts/UI/PhoneUIController.Milagros.cs` y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/`.  
**Resoluciones evaluadas:** Móvil apaisado (`2400x1080`, `1280x720`) y PC (`1920x1080`).

---

## 1. Resumen de Verificación por Criterio

| Criterio | Estado | Evidencia (`archivo:línea`) |
| --- | --- | --- |
| Iconos sin cuadros blancos (R27) | PASS | `PhoneUIController.cs:1688-1695` (`img.enabled = icon != null`, `FallbackGlyph`); `PhoneUIController.Milagros.cs:153`; `PhoneUIController.Apps.cs:215`; los 16 `icon_app_*.png` existen en `Resources/UI/Phone/` |
| Nombres sin cortar >= 14 pt (R28.4) | PARCIAL | `PhoneUIController.cs:1709-1720` fija `fontSize = 14` y `VerticalOverflow.Truncate` sin `UIFontHelper.ScaleFontSize`; `Apps.cs` y `Milagros.cs` ajustados para Texto Grande |
| Apps de ciudad ocultas o bloqueadas (R37) | PARCIAL (BUG en `Multijugador.cs`) | `PhoneUIController.Mapa.cs:157-173` bloquea `Mapa` con aviso claro; `PhoneUIController.Multijugador.cs:12-123` **no** verifica `CityAccessConfig.IsCityAccessAllowed` |
| Sin Spotify ni YouTube (R29) | PASS (UI limpia) | `PhoneUIController.cs:1307` muestra `Radio Elqui`; campos privados residuales `spotifyLogo`/`youtubeLogo` sin uso en `PhoneUIController.cs:143-144, 405-406` |
| Insignias de avisos (`RefreshBadge`) | PASS | `PhoneUIController.cs:1229-1238` suma paquetes listos + misiones cobrables + mensajes sin leer; se actualiza en `BuildUI`, `TogglePhone`, `OpenToView` y cada 1 s en `Update` |
| Volver al inicio sin pantalla vacía | PASS | `PhoneUIController.cs:1218-1226` (`NavigateBack` -> `ShowHome`); `Apps.cs` (`121, 249, 502, 666`) y `Milagros.cs:85` incluyen botón `"Volver al Inicio del Teléfono"` |
| Milagros: sin doble cobro/toque y explica por qué no se puede usar | CORREGIDO | `PhoneUIController.Milagros.cs:166-179, 229-297` (protección anti doble toque en `EquipButton` + `BuildMiracleAvailabilityReason`) |

---

## 2. Hallazgos Detallados (`archivo:línea`)

### 2.1. Corregidos en el alcance permitido

1. **`Assets/_Projet/Scripts/UI/PhoneUIController.Milagros.cs:166-179, 248-297`** — *Milagros desbloqueados no explicaban por qué no se podían usar*:
   - **Problema:** `CreateMiracleItemCard` solo mostraba el progreso de hazaña cuando `!isUnlocked`, pero si el milagro estaba desbloqueado y no se podía usar (restaurante cerrado, chef en fatiga, milagro en recarga, otro milagro activo o partida Chef VS Chef activa según `MiracleManager.TryActivateMiracle`), la tarjeta no mostraba ninguna explicación.
   - **Corrección:** Agregado `BuildMiracleAvailabilityReason(...)` y etiqueta `MiracleAvailabilityReason` en tarjetas desbloqueadas, además de mensaje explícito cuando `MiracleManager.Instance == null`.

2. **`Assets/_Projet/Scripts/UI/PhoneUIController.Milagros.cs:229-245`** — *Riesgo de doble toque en botón `Equipar`*:
   - **Problema:** El listener de `EquipButton_{miracleID}` no bloqueaba pulsaciones repetidas en el mismo frame antes de reconstruir `ShowMilagros()`.
   - **Corrección:** Agregada guardia local `equipTriggered` + `btn.interactable = false` inmediato al pulsar (restaurada solo si `EquipMiracle` retorna `false`).

3. **`Assets/_Projet/Scripts/UI/PhoneUIController.Milagros.cs:117, 159-165`** — *Alturas justas ante salto de línea / Texto Grande*:
   - **Problema:** `statsLine` (`20 px`) y `cardHeight` (`198/216 px`) podían recortar la segunda línea en modo Texto Grande (`UIFontHelper.IsLargeTextEnabled()`).
   - **Corrección:** Ampliadas las alturas (`statsLine = 36`, `desc = 44`, `feat/reason = 34-38`, `cardHeight = 256/238`).

4. **`Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs:164, 180, 646`** — *Alturas justas en `ShowPersonal` (sin ayudante) y `ShowAjustes`*:
   - **Corrección:** Ampliada `PersonalNoHelperCard` (`156 -> 176`, `help` `92 -> 112`) y `SettingsTextScaleCard` (`132 -> 144`) para evitar recorte en Texto Grande.

### 2.2. Hallazgos fuera del alcance de edición (solo documentados, sin tocar archivos)

1. **`Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs:12-123` y `PhoneUIController.cs:1328`** — *App de ciudad `Multijugador` accesible con ciudad bloqueada (R37)*:
   - `ShowMapa()` (`PhoneUIController.Mapa.cs:157-173`) sí verifica `!CityAccessConfig.IsCityAccessAllowed(out _)` y muestra `MapLockedCard`, pero `ShowMultijugador()` abre el lobby P2P, cooperativo, intercambio y prueba VS sin verificar `CityAccessConfig.IsCityAccessAllowed(out _)`.
   - Recomendación: aplicar la misma guarda `CityAccessConfig.IsCityAccessAllowed(out _)` en `ShowMultijugador()` (o bloquear/ocultar `Tile_Multijugador` en `ShowHome()`).

2. **`Assets/_Projet/Scripts/UI/PhoneUIController.cs:1709-1720`** — *Etiquetas de `CreateAppTile` fijas a 14 pt con `Truncate`*:
   - `label.fontSize = 14` no usa `UIFontHelper.ScaleFontSize(14, 14)` y usa `VerticalOverflow.Truncate` en una caja de `36%` de `102 px` (`~33.7 px`), lo que puede cortar nombres largos como `"Multijugador"` o `"Radio Elqui"` si envuelven a 2 líneas.

3. **`Assets/_Projet/Scripts/UI/PhoneUIController.cs:143-144, 181, 405-406`** — *Campos privados heredados de Spotify/YouTube*:
   - No se renderizan en UI (el lanzador muestra `Radio Elqui`), pero persisten `spotifyLogo`, `youtubeLogo` y `Resources.Load` en `LoadResources()`.

---

## 3. Pruebas EditMode Agregadas

- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/QaTelLanzadorEditModeTests.cs` (`[Category("VDC_QA_TEL_LANZADOR")]`)
- **Casos (6):**
  1. `LauncherHome_IconsWithoutWhitePlaceholders_NoSpotifyOrYouTube_AndMin14Pt`
  2. `LauncherHome_FitsCleanlyAcrossMobileAndDesktopResolutions` (`2400x1080`, `1280x720`, `1920x1080`)
  3. `NavigationBackFromApps_ReturnsToHomeWithoutEmptyScreen`
  4. `LauncherBadge_RefreshBadgeUpdatesTabBadgeState`
  5. `MilagrosApp_ExplainsWhyUnavailable_AndPreventsDoubleTapOnEquip`
  6. `CityApps_MapaShowsLockedNotice_WhenCityLocked`
- **Estado de ejecución:** `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
