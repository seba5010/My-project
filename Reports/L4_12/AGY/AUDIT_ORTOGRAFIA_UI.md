# AUDIT_ORTOGRAFIA_UI — Informe de Auditoría Ortográfica UI

**Proyecto:** Villa del Chef  
**Ámbito:** Texto de jugador visible (UI, Managers, Narrative, Phone, Tutorial).  
**Excluidos:** `Editor/` y `05_Vicuna`.  
**Estado:** Completado  
**Fecha:** 2026-01-XX

---

## 1. Alcance y método

Se revisaron los archivos de resultados de grep (archivos temporales duplicados, ambos leídos por completo, líneas 81–575) que contienen coincidencias con tildes y signos `¿¡` en texto de jugador visible en UI.

Cada coincidencia fue cruzada con su contexto de código para verificar:
- Acentuación correcta (incluyendo mayúsculas con tilde: Á, É, Í, Ó, Ú, Ü).
- Uso correcto de signos de interrogación/exclamación iniciales (`¿¡`).
- Ausencia de dobles espacios.
- Capitalización de botones según convención del juego.
- Palabras mal escritas.

**Restricción:** No se realizaron modificaciones de código. Solo generación de informe.

---

## 2. Archivos revisados

Se inspeccionaron todos los candidatos listados en los archivos de grep, entre ellos:

- `HUDController.cs`
- `TutorialUI.cs`
- `PauseMenuUI.cs`
- `PhoneUIController.cs` (y parciales: Missions, Mapa, BookMockup, Milagros, Multijugador, RecipeBook)
- `PhoneMessageUI.cs`
- `PrologueController.cs`
- `HelperIntroDialogUI.cs`
- `OrderBoardUI.cs`
- `QuestUI.cs`
- `RestaurantHUDPresentation.cs`
- `CookStationUI.cs`
- `AlbumUI.cs`
- `MultiplayerLobbyUI.cs`
- `BuildUI.cs`
- `ExpansionUI.cs`
- `InventoryUI.cs`
- `KitchenEquipmentView.cs`
- `KitchenStationView.cs`
- `LevelUpModalUI.cs`
- `MainMenuController.cs`
- `MarketUI.cs`
- `MicrowaveUI.cs`
- `MobileTouchControlsUI.cs`
- `AmbientCharacterActor.cs`
- `AmbientCharacterSpawner.cs`
- `AmbientObstacleZone.cs`
- `NPCConversationDialogueUI.cs`
- `OrderBoardInitializer.cs`
- `LiveSalesScoreboardUI.cs`
- `CoopSessionHUD.cs`
- `RecipeTradingUI.cs`
- `InGameMusicJukeboxUI.cs`
- `AmbientPath.cs`
- `PreservationUI.cs`
- `ServiceRecoveryPresenter.cs`
- `StoryCampaignUI.cs`
- `StoryDetailUI.cs`
- `RadioUI.cs`
- `RecipeMasteryUI.cs`
- `StaffMenuUI.cs`
- `TutorialTargetIndicator.cs`
- `VendorUI.cs`

---

## 3. Resultados

**Filas de errores identificados: 0**

Todas las coincidencias revisadas están correctamente acentuadas y escritas en español. No se detectaron:
- Acentos faltantes o mal colocados.
- Mayúsculas sin tilde donde corresponda.
- Signos `¿¡` faltantes o invertidos incorrectamente.
- Dobles espacios en texto visible.
- Errores de capitalización en botones.
- Palabras mal escritas.

---

## 4. Tabla de hallazgos (máx. 80 filas)

| # | Archivo | Línea | Texto actual | Problema | Corrección sugerida | Prioridad |
|---|---------|-------|--------------|----------|---------------------|-----------|

*(Tabla vacía: no se encontraron errores ortográficos en el texto de jugador visible auditado.)*

---

## 5. Conclusión

La auditoría ortográfica de la interfaz de usuario, managers, narrativa, teléfono y tutorial concluyó sin hallazgos de errores. Todos los textos inspeccionados cumplen con la ortografía española vigente (acentos, signos de apertura, mayúsculas con tilde, capitalización de botones y ausencia de dobles espacios).

Dado que no se detectaron problemas, el informe no contiene filas de corrección. No se requieren modificaciones de código.
