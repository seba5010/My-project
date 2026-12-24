# QA_FUENTES_MOVIL — Auditoría de Legibilidad Tipográfica (R28.4)

- **Fecha**: 2026-12-24
- **Regla auditada**: `AGENTS.md` R28 punto 4 (tamaño mínimo 14 pt en UI móvil legible, sin división de `fontSize` por `scaleFactor` o `Screen.dpi`, y `resizeTextMinSize >= 14`).
- **Alcance**: `Assets/_Projet/Scripts/UI` y `Assets/_Projet/Scripts/Core` (excluyendo `Editor`), limitado a UI presente en `02_Restaurant` y `03_Prologue`.

---

## 1. Cambios Realizados

| Archivo | Línea | Valor Antes | Valor Después | Notas |
| --- | --- | --- | --- | --- |
| `Assets/_Projet/Scripts/UI/PrologueVisualController.cs` | 380–384 | `int minRefFontSize = Mathf.Max(24, Mathf.CeilToInt(16f / Mathf.Max(0.5f, scale)));` | `int minRefFontSize = UIFontHelper.ScaleFontSize(24, 24);` | Elimina división de tamaño de fuente por `canvas.scaleFactor` manteniendo mínimo de 24 pt (`03_Prologue`). |
| `Assets/_Projet/Scripts/UI/StaffMenuUI.cs` | 836 | `t.resizeTextMinSize = 12;` | `t.resizeTextMinSize = 14;` | Eleva piso de BestFit en botones de `StaffMenuUI` (`02_Restaurant`). |
| `Assets/_Projet/Scripts/UI/CharacterCardUI.cs` | 136 | `UIFontHelper.ApplyCozyStyle(nameText, 12, ...)` | `UIFontHelper.ApplyCozyStyle(nameText, 14, ...)` | Nombre en tarjeta de personaje (`Bind`). |
| `Assets/_Projet/Scripts/UI/CharacterCardUI.cs` | 139 | `UIFontHelper.ApplyCozyStyle(statusText, 10, ...)` | `UIFontHelper.ApplyCozyStyle(statusText, 14, ...)` | Estado en tarjeta de personaje (`Bind`). |
| `Assets/_Projet/Scripts/UI/CharacterCardUI.cs` | 193 | `UIFontHelper.ApplyCozyStyle(nameTxt, 12, ...)` | `UIFontHelper.ApplyCozyStyle(nameTxt, 14, ...)` + `HorizontalWrapMode.Wrap` | Nombre en tarjeta procedural (`100x130`), con wrap para evitar truncamiento. |
| `Assets/_Projet/Scripts/UI/CharacterCardUI.cs` | 206 | `UIFontHelper.ApplyCozyStyle(statusTxt, 10, ...)` | `UIFontHelper.ApplyCozyStyle(statusTxt, 14, ...)` + BestFit (`min=14`, `max=ScaleFontSize(14)`) | Estado en tarjeta procedural sin truncamiento. |
| `Assets/_Projet/Scripts/UI/MarketUI.cs` | 246 | `UIFontHelper.ApplyCozyStyle(t, 13, ...)` | `UIFontHelper.ApplyCozyStyle(t, 14, ...)` + BestFit (`min=14`, `max=ScaleFontSize(14)`) | Pestañas de filtro del mercado en `02_Restaurant`. |
| `Assets/_Projet/Scripts/UI/VendorUI.cs` | 328 | `UIFontHelper.ApplyCozyStyle(dialogueText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(dialogueText, 14, ...)` | Diálogo del vendedor (`330x32`). |
| `Assets/_Projet/Scripts/UI/VendorUI.cs` | 352 | `UIFontHelper.ApplyCozyStyle(restockTimerText, 12, ...)` | `UIFontHelper.ApplyCozyStyle(restockTimerText, 14, ...)` | Temporizador de reposición (`330x22`). |
| `Assets/_Projet/Scripts/UI/VendorUI.cs` | 386 | `UIFontHelper.ApplyCozyStyle(merchantBondText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(merchantBondText, 14, ...)` | Vínculo narrativo del comerciante (`580x38`). |
| `Assets/_Projet/Scripts/UI/VendorUI.cs` | 760 | `UIFontHelper.ApplyCozyStyle(detailT, 12, ...)` | `UIFontHelper.ApplyCozyStyle(detailT, 14, ...)` | Detalle de misión de arco (`350x52`). |
| `Assets/_Projet/Scripts/UI/VendorUI.cs` | 1096 | `UIFontHelper.ApplyCozyStyle(stockT, 13, ...)` | `UIFontHelper.ApplyCozyStyle(stockT, 14, ...)` | Stock en catálogo de tienda (`400x22`). |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` | 826 | `UIFontHelper.ApplyCozyStyle(progressIdentityMetricsText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(progressIdentityMetricsText, 14, ...)` | Métricas de identidad del restaurante. |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` | 843 | `UIFontHelper.ApplyCozyStyle(decorText, 12, ...)` | `UIFontHelper.ApplyCozyStyle(decorText, 14, ...)` + BestFit (`min=14`, `max=ScaleFontSize(14)`) | Etiqueta de decoración desbloqueada (`100x40`). |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` | 945 | `UIFontHelper.ApplyCozyStyle(descText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(descText, 14, ...)` | Descripción de episodio de historia. |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` | 1081 | `UIFontHelper.ApplyCozyStyle(detailUnlockConditionText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(detailUnlockConditionText, 14, ...)` | Condición de desbloqueo en detalle de historia. |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` | 1193 | `UIFontHelper.ApplyCozyStyle(storyActText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(storyActText, 14, ...)` | Etiqueta de acto y capítulo. |
| `Assets/_Projet/Scripts/UI/StoryDetailUI.cs` | 270 | `UIFontHelper.ApplyCozyStyle(unlockConditionText, 13, ...)` | `UIFontHelper.ApplyCozyStyle(unlockConditionText, 14, ...)` | Condición de desbloqueo en modal de detalle. |

---

## 2. Casos Dejados Intencionalmente Sin Cambios

1. **`PhoneUIController.cs` (líneas 2209, 2221, 2275, 3303, 3589) y `PhoneUIController.Mapa.cs` (líneas 409, 462, 551)**:
   - Pasan `11`, `12` o `13` (incluyendo el ícono `"❄️"` en la línea 2221) al método `AddFullText(...)`, pero `AddFullText` en `PhoneUIController.cs:3680` ya fuerza `UIFontHelper.ScaleFontSize(Mathf.Max(15, size), 15)`, por lo que en runtime todos se renderizan a **>= 15 pt**.
2. **`Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs` (líneas 153, 319)**:
   - UI exclusiva del modo VS (`ArenaVsRuntimeZone`), fuera del alcance solicitado.
3. **`Assets/_Projet/Scripts/UI/Multiplayer/CoopSessionHUD.cs` (líneas 107, 109, 127), `MultiplayerLobbyUI.cs` (líneas 296, 369, 414, 434, 534, 763, 785) y `RecipeTradingUI.cs` (línea 344)**:
   - UI exclusiva de sesiones multijugador/coop y lobby, dejada sin cambios fuera del flujo principal de `02_Restaurant` / `03_Prologue`.
4. **`Assets/_Projet/Scripts/Core/`**:
   - Sin hallazgos: todas las asignaciones `fontSize` están entre `16` y `30` pt, sin divisiones por `scaleFactor`/`Screen.dpi` ni `resizeTextMinSize < 14`.

---

## 3. Verificación (`python Reports/Dispatch/precompila.py`)

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (150 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```

