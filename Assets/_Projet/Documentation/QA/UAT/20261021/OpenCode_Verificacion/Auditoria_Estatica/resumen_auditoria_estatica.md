# Auditoría estática complementaria — OpenCode — 2026-10-21

Árbol verificado: HEAD `3da2878c`, worktree con cambios locales (sin commit/push).
Unity: `6000.6.2f1`. Fecha de ejecución: 2026-10-21 (America/Santiago).

Esta auditoría es **complementaria**: no sustituye los 8 casos visuales del Bloque 1 del
`PROTOCOLO_MAESTRO_PRUEBAS_JUEGO.md` ni los 26 casos manuales restantes.

## Resultados

| # | Chequeo | Resultado | Evidencia / observación |
|---|---------|-----------|--------------------------|
| 1 | PPU de mobiliario de cocina | **PASS** | 88/88 `.png.meta` en `Assets/_Projet/Art/Furniture/Kitchen/` con `spritePixelsToUnits: 32`. CSV: `Compilacion/auditoria_ppu_cocina.csv`. |
| 2 | Formato de platos preparados | **PASS parcial** | 90/90 PNG en `Art/Food/InUse/PreparedDishes/` son 64×64 RGBA. |
| 3 | PPU canónico de platos preparados | **FAIL (contrato)** | 90/90 copias de `Art/Food/InUse/PreparedDishes/` tienen **PPU 32**; AGENTS §7 exige **PPU 16**. CSV: `Compilacion/auditoria_platos.csv`. |
| 4 | Copia runtime de platos en `Resources` | **FAIL (contrato)** | Solo existen 2 copias PPU 16 en `Resources/Food/InUse/PreparedDishes/`: `rec_completo_italiano.png` y `rec_completo_italiano_dish.png`. Las otras 88 recetas no tienen copia PPU 16. |
| 5 | Referencia de `rec_completo_italiano` | **FAIL (contrato)** | `Resources/Recipes/rec_completo_italiano.asset` referencia `icon` y `finishedDishSprite` con GUID `2cae125598649b81fc8c82d87b3af387`, que corresponde a `Art/Food/InUse/PreparedDishes/rec_completo_italiano.png.meta` (**PPU 32**), no a la copia PPU 16 de `Resources` (GUID `3e0184eb3aea4694acbe58d38dba831a`). |
| 6 | ScriptableObjects de estaciones del año | **PASS** | 4 assets en `Resources/Seasons/`: `season_verano`, `season_otono`, `season_invierno`, `season_primavera`. |
| 7 | Pizarra de especial del chef | **PASS (existencia)** | `RestaurantBootstrap.cs` crea `Blackboard_ChefSpecial` (línea ~1158) si no existe en escena. |
| 8 | Reloj del teléfono vs reloj del mundo | **PASS (código)** | `PhoneUIController.cs` línea ~298 usa `WorldClockManager.Instance.GetFormattedTimeString()` con fallback a `DateTime.Now`. No se observó desacople estático. |
| 9 | Anclajes de pausa y reloj | **PASS** | `PauseMenuUI.cs` línea 129: `(-195, -16)`; `DayNightClockUI.cs` línea 199: `(-16, -16)`. Coincide con el protocolo 1.2. |
| 10 | Banner de frenesí | **PASS con observación** | `FrenzyUI.cs` construye `FrenzyHUD_Banner` y lo activa; `CenterAlertSequenceRoutine` (línea ~343) no tiene llamadores en el código revisado. El banner se vio funcionando en `caso_04`. |
| 11 | Recursos del tutorial | **FAIL parcial (build)** | `Resources/UI/chef_mentor_portrait.png` y `Resources/UI/Panels/ui_parchment_9slice.png` existen. `tutorial_pointer_arrow.png` **no** existe bajo `Resources/UI/`; solo en `Art/UI/Icons/tutorial_pointer_arrow.png`. `TutorialTargetIndicator.cs` hace `Resources.Load<Sprite>("UI/tutorial_pointer_arrow")`; en Editor cae a `AssetDatabase` (por eso el GUI puede mostrar la flecha), pero en build usa un **rectángulo amarillo procedimental** de 16×24, no la flecha dorada del contrato. |
| 12 | Parchamento interior del menú | **PASS (existencia)** | `MainMenuVisualController.EnsureInnerParchment()` crea `InnerParchment` y carga `UI/Panels/ui_parchment_9slice`. El defecto visual del prompt inferior es de layout/duplicación, no de asset faltante. |
| 13 | Atlas de UI en el mundo (16:9) | **FAIL visual observado** | En las capturas GUI 1920×1080 `caso_02_hud_pausa.png` y `caso_06_variedad_mesas.png` la zona del comedor aparece cubierta por una **captura viva del HUD** repetida (incluye hora, nivel, oro y textos dinámicos). No se reprodujo en 2400×1080. No se localizó una creación explícita de `RenderTexture` en los scripts de runtime revisados; se documenta como defecto de renderizado/material de UI a aislar. |

## Lectura de los hallazgos

- **PPU de cocina**: correcto y coherente con AGENTS §4.7 (32).
- **Platos preparados**: el pipeline de arte mantiene 64×64, pero el PPU 32 sistemático y la referencia de receta a la copia de `Art` incumplen AGENTS §7 (PPU 16). La copia PPU 16 de `Resources` existe para el Completo Italiano, pero no es la que usa la receta.
- **Flecha del tutorial**: el recurso existe, pero mal ubicado para `Resources.Load`. En el Editor se ve por el fallback de `AssetDatabase`; en un build el jugador vería un rectángulo amarillo. Esto es un defecto de build, no solo visual.
- **Atlas de UI**: el fenómeno es intermitente/dependiente de resolución en las capturas; se debe revisar el canvas de HUD, el material del fondo del comedor y cualquier RenderTexture de UI. No se corrigió nada.

## Comandos de verificación reproducibles

```powershell
# PPU de cocina y platos
Get-ChildItem "Assets/_Projet/Art/Furniture/Kitchen" -Recurse -Filter *.png.meta |
  Select-String "spritePixelsToUnits"
Get-ChildItem "Assets/_Projet/Art/Food/InUse/PreparedDishes" -Filter *.png.meta |
  Select-String "spritePixelsToUnits"

# Referencia de la receta canónica
Select-String "Assets/_Projet/Resources/Recipes/rec_completo_italiano.asset" -Pattern "m_Sprite|guid"
```

## Restricciones respetadas

- No se modificaron sprites, escenas, prefabs, recetas ni código de producto.
- No se hicieron commits ni push.
- Las capturas y logs persistentes están en
  `Assets/_Projet/Documentation/QA/UAT/20261021/OpenCode_Verificacion/`.
