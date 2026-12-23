# VDC-L2-08 — Celebración de cobro y LevelUpModalUI

**Fecha:** 2026-12-17
**Agente:** Subq Savant (SubQ Savant 1.4 Free via opencode)
**Estado:** ENTREGADA_PARA_REVISION

## 1. Verificación previa (lo heredado no se rehízo)

La tarjeta ya tenía avance de Antigravity y de una corrida de Codex (cortada por límite de uso; ver `Reports/L4_12/AGY/03_L2-08.out.txt`). Se auditó y se conservó:

- `Assets/_Projet/Scripts/Managers/QuestManager.cs:68` evento estático `OnQuestRewardClaimed`; `:1175-1185` acredita oro (`AddCoins` con `CoinSource.Recompensa`), XP (`AddExperience`) y reputación; `:1205` emite el evento tras persistir; `:1283-1300` invocación resiliente R34 (omite objetos Unity destruidos y aísla excepciones por suscriptor).
- `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:587-607` toast de esquina de 2.5 s con “+N oro +M XP” y `PlayCoin` (`:600`); `:389-458` construye el toast; `:649-655` el CanvasGroup nunca bloquea raycasts.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:261-269` `PlayCoin` con dedupe por frame (`lastCoinFrame`), de modo que el aviso del toast y el evento de monedas del mismo cobro suenan una sola vez.
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs` ya existía con `Describe(...)` (“Desbloqueaste: … / En nivel N+1: …”), instalación bajo el tracker (`:25-31`) y reubicación en esquina.
- `Assets/_Projet/Scripts/Core/Editor/QuestTrackerEditModeTests.cs:192` prueba del cobro: evento estático, toast visible, texto con misión/oro/XP y anclaje (1,1). En `Reports/L4_12/pass37/editmode.xml` el fixture `QuestTrackerEditModeTests` figura 5/5 en verde.

## 2. Cambios de esta entrega

- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:89-93`: la superficie del panel ahora es `raycastTarget = true` (mientras está visible, un toque sobre el pergamino no atraviesa hacia la cocina/HUD); el panel sigue inactivo por defecto, así que no deja bloqueadores fantasma (AGENTS §4.6.1).
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:73` y `:163`: guardas `panelRoot == null` para que el modal sea seguro de usar/probar aun sin `Awake`.
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:146`: `Describe` ya no asume que el callback `unlocked` no sea nulo.
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:175-197`: se extrajo `ApplyPendingDescription()` (público para EditMode) desde `LateUpdate`; sin cambio de comportamiento en juego.
- `Assets/_Projet/Scripts/Core/Editor/LevelUpModalEditModeTests.cs` (NUEVO): 6 pruebas EditMode.
- `AGENTS.md:123` (regla 13, punto 8): se corrigió la contradicción con la decisión del dueño del 2026-12-17 (`Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt`): el comedor inicial es humilde con 4 mesas `table_wood` + sillas `chair_wood` (sección 4.6) y las mesas blancas/caoba/bistró se compran después. No se tocó nada más de AGENTS.md.
- `Reports/L4_12/AGY/VDC-L2-08.md`: este informe.
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md`: entrada de bitácora de esta sesión.

## 3. Anclaje y raycasts (R14 / §4.6.1)

- En escena (`02_Restaurant.unity:25901`, `:25906`) el objeto `LevelUpModal` está inactivo por defecto y serializado centrado (680x440, `:25925-25929`); no se editó la escena (prohibido en esta tarea).
- En tiempo de ejecución `LevelUpModalUI.ConfigureLayout()` (`LevelUpModalUI.cs:71-122`) lo reancla a `(1,1)`, 440x226 y lo posiciona debajo del toast del tracker (`:124-134`), por lo que nunca se presenta centrado. El Canvas propio usa `overrideSorting` con orden 852 (sobre el teléfono, 850).
- Higiene de raycasts: fondo del panel bloquea; textos e imágenes decorativas quedan `raycastTarget = false` (vía `UIFontHelper.ApplyCozyStyle` y `SetupButton`); el botón de cierre sí recibe el toque y es el último hermano (`LevelUpModalUI.cs:98-120`).
- R27: las `Image` solo se habilitan si hay sprite (`:85-86`, `:104-105`); se reutilizan sprites existentes (`UI/Panels/ui_parchment_9slice`, `UI/Buttons/ui_button_success_9slice`, `UI/Icons/ui_icon_coin_3d` en el toast) y no se creó arte nuevo.

## 4. Supuestos

- “Celebración de cobro” = toast de esquina del tracker + acreditación real de oro/XP + `PlayCoin`; no se abre ningún modal central al cobrar.
- El bono de nivel (+50 por nivel) ya existía en `LevelUpModalUI.HandleLevelUp` y es la única fuente de ese bono (`ProgressionManager` no acredita monedas al subir).
- `RecipeManager` procesa `OnLevelUp` antes de `LateUpdate`, por eso la descripción se rellena ahí; si no está disponible se usa el texto de respaldo.
- La escena actual sigue serializada con el modal centrado-inactivo: el layout correcto lo impone el runtime, igual que el tracker L2-07.

## 5. Pendientes / no hecho

- No se ejecutó Unity (lo corre Claude): compilación y suite EditMode pendientes de revisión.
- Capturas 16:9 y 20:9 del toast/modal pendientes (requieren Play Mode).
- Arte nuevo del modal/toast: no se creó (regla de arte). Ganchos listos con sprites existentes; Codex puede proponer mejoras en `PlanLanzamiento/Arte/Candidatos/`.
- El estado de la tarjeta en el plan lo cambia Dirección, no esta sesión.

## 6. Tests creados

`Assets/_Projet/Scripts/Core/Editor/LevelUpModalEditModeTests.cs` (categoría `VDC_L2_CELEBRATION`):

- `Describe_ListsCurrentLevelUnlock_AndNextLevelRecipe`
- `Describe_FallsBackToBonusWording_AndSkipsHiddenOrExperimentalRecipes`
- `ConfigureLayout_MovesSerializedCenterModal_ToTopRightCorner_AbovePhone`
- `ConfigureLayout_RaycastHygiene_PanelSurfaceBlocks_TextsDoNot_ButtonDoes`
- `ConfigureLayout_R27_EveryEnabledImageHasSprite`
- `HandleLevelUp_ShowsTopRightPanel_CreditsBonus_AndCloseHides`

Usan `MockSaveManager` en memoria (R19), nunca el save real del jugador.
