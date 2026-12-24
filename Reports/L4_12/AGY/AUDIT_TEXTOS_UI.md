# AUDIT_TEXTOS_UI — Auditoría de textos visibles al jugador (UI)

**Proyecto:** Villa del Chef  
**Ruta auditada:** `Assets/_Projet/Scripts/UI` (excluido `Editor`, `05_Vicuna`, VS-mode exclusivo)  
**Ruta del reporte:** `Reports/L4_12/AGY/AUDIT_TEXTOS_UI.md`  
**Modalidad:** Solo lectura. No se modificaron archivos fuente.  
**Categorías:**  
(a) Inglés que ve el jugador  
(b) Español sin tilde / ñ  
(c) Errores ortográficos obvios  

---

## 1. Hallazgos confirmados

| # | Archivo | Línea | Texto actual | Texto propuesto | Categoría |
|---|---------|-------|-------------|-----------------|-----------|
| 1 | `KitchenStationView.cs` | 92 | `"Chef"` (etiqueta visible de `K.Button`) | `"Cocinero"` | (a) inglés visible |
| 2 | `CookStationUI.cs` | 193 | `"Chef"` (etiqueta visible de `K.Button`, botón "ChooseChef") | `"Cocinero"` | (a) inglés visible |
| 3 | `CookStationUI.cs` | 288 | `"Chef"` (texto de `K.Text`, fallback de retrato visible) | `"Cocinero"` | (a) inglés visible |
| 4 | `CookStationUI.cs` | 844 | `"+{XP} XP"` (recompensa de experiencia visible) | `"PX"` (o dejar `"XP"` según criterio del equipo) | (a) inglés visible / abreviatura |
| 5 | `CookStationUI.cs` | 895 | `"Chef"` (etiqueta visible de `MobileButton`, botón "ChooseChef" móvil) | `"Cocinero"` | (a) inglés visible |
| 6 | `PhoneUIController.MusicUnified.cs` | 664 | `"Info"` (etiqueta de `MusicButton`) | `"Información"` | (a) inglés visible |

**Total: 6 hallazgos confirmados.** Todos son textos en inglés visibles al jugador (categoría a). No se detectaron textos en español sin tilde/ñ ni errores ortográficos obvios en los archivos inspeccionados.

---

## 2. Detalle de cada hallazgo

### 1. KitchenStationView.cs:92
```csharp
var chefBtn = K.Button(roleButtons, "Chef", 65, 24, 124, 48, "Chef", () => SelectRole(false), ...);
```
El 7mo parámetro de `K.Button` es el texto visible (`label`). `"Chef"` se muestra al jugador. Propuesta: `"Cocinero"`.

### 2. CookStationUI.cs:193
```csharp
var chooseChefBtn = K.Button(artboard, "ChooseChef", 655, 571, 140, 44, "Chef", () => SelectActor(false), ...);
```
El 7mo parámetro de `K.Button` es `"Chef"`, texto visible en el botón de selección de chef. Propuesta: `"Cocinero"`.

### 3. CookStationUI.cs:288
```csharp
portraitFallback = K.Text(disc.transform, "PortraitFallback", 51, 51, 96, 72, "Chef", 22, K.Cream).transform;
```
La firma de `K.Text` es `(parent, name, x, y, w, h, text, size, color, ...)`; el 7mo parámetro `"Chef"` es texto visible como fallback de retrato. Propuesta: `"Cocinero"`.

### 4. CookStationUI.cs:844
```csharp
K.Text(recipeDetail, "SaleReward", 1117, 475, 250, 35,
    selectedOperation != null ? (selectedOperation.craft != null ? $"+{selectedOperation.craft.experienceReward} XP" : "Transferencia sin energía")
    : recipe.outputIngredient != null ? $"+{recipe.experienceReward} XP" : VillaDelChef.Economy.ChileanCurrency.Format(recipe.sellPrice),
    ...);
```
Se muestra al jugador `+{N} XP` donde `"XP"` es una abreviatura en inglés (experience points). Propuesta: `"PX"` (puntos de experiencia) o mantener `"XP"` según criterio del equipo de localización.

### 5. CookStationUI.cs:895
```csharp
mobileChef = MobileButton(mobileRoot, "ChooseChef", "Chef", () => SelectActor(false), mobileButtonSprite);
```
La firma de `MobileButton` es `(parent, name, caption, action, sprite)`; el 3er parámetro `"Chef"` es el texto visible del botón móvil. Propuesta: `"Cocinero"`.

### 6. PhoneUIController.MusicUnified.cs:664
```csharp
MusicButton(buttons, "Info", 63, () => OpenMusicCredits(song.creditUrl), MusicSecondary);
```
La firma de `MusicButton` es `(parent, title, width, action, ...)`; el 2do parámetro `"Info"` es el texto visible del botón. Propuesta: `"Información"`.

---

## 3. Verificados y descartados (no son hallazgos)

- `KitchenEquipmentView.cs:39` — `"Close"` es el nombre interno (2do parámetro de `K.Button`), el texto visible es `"×"`.
- `KitchenEquipmentView.cs:50` — `"Comprar"` ya está en español.
- `KitchenStationView.cs:94` / `:96` — `"Ayudante"` y `"×"` correctos.
- `CookStationUI.cs:186` — etiqueta vacía `""`.
- `CookStationUI.cs:190` / `:195` / `:896` — `"🧪 Experimentar"` / `"Ayudante"` ya en español.
- `CookStationUI.cs:789-790` — `DiscardCaption` es una cadena calculada en español (`"Porciones descartadas: ..."`).
- `CookStationUI.cs:844` rama alternativa — `"Transferencia sin energía"` ya en español.
- `PhoneUIController.cs:455-479, 865-884` — `"Play"`, `"Quit"`, `"Close"`, `"Cancel"` son `name.Contains` (nombres de GameObject), no textos asignados a UI visible.
- Todos los nombres `"Label"`, `"Status"`, `"Info"`, `"Close"`, `"Buy"`, etc. usados como nombre de GameObject no son texto visible.

---

## 4. Textos en español ya correctos (sin hallazgo)

Vistos con tilde/ñ correcta en: `AlbumUI`, `CookStationUI` (títulos, botones), `CraftingUI`, `HelperIntroDialogUI`, `HUDController`, `MobileTouchControlsUI`, `OrderBoardInitializer`, `OrderBoardUI`, `MainMenuController`, `OrderCardUI`, `LiveSalesScoreboardUI`, `MultiplayerLobbyUI`, `PhoneUIController.Mapa`, `PrologueController`, `QuestHUDTrackerUI`, `RecipeLockTooltip`, `RestaurantHUDPresentation`, `ServiceRecoveryPresenter`, `StaffMenuUI`, `StoryCampaignUI`, `TutorialTargetIndicator`, `VendorUI`, `PhoneUIController.MusicUnified` (líneas 221-275, 646-661).

Ejemplos correctos verificados: `"Cerrar"`, `"Eliminar"`, `"Ayudante"`, `"Cliente"`, `"Aceptar"`, `"Rechazar"`, `"Comprar"`, `"Contratar"`, `"MAPA"`, `"Volver"`, `"Confirmar"`, `"Cancelar"`, `"Sí/No"`, `"Pausar/Cargando/Reproducir"`, `"Bucle: ..."`, `"Unirse"`, `"Añadir"`, `"Reproducir"`, `"Cola"`, `"Oculta"`, `"Sin audio"`, `"Favoritos"`, `"¡Comenzar!"`, `"BLOQUEADA"`, `"Maestría"`, `"Conservación / almacenamiento"`, etc.

---

## 5. Archivos UI inspeccionados (hechos)

`KitchenStationView`, `CookStationUI`, `KitchenEquipmentView`, `PhoneUIController.MusicUnified`, `PhoneUIController.cs` (líneas 455-479, 865-884), `PhoneUIController.Mapa`, `PrologueController`, `HUDController`, `CraftingUI`, `MainMenuController`, `OrderBoardInitializer`, `OrderBoardUI`, `VendorUI`, `HelperIntroDialogUI`, `QuestHUDTrackerUI`, `RestaurantHUDPresentation`, `StoryCampaignUI`, `StaffMenuUI`, `AlbumUI`, `MobileTouchControlsUI`, `OrderCardUI`, `LiveSalesScoreboardUI`, `MultiplayerLobbyUI`, `RecipeLockTooltip`, `ServiceRecoveryPresenter`, `TutorialTargetIndicator`.

---

## 6. Archivos UI aún no revisados (pendientes)

Casi 60 archivos UI en `Assets/_Projet/Scripts/UI/`. Destacan sin revisar: `BuildUI`, `CropSelectionUI`, `ExpansionUI`, `InventoryUI`, `MarketUI`, `PauseMenuUI`, `PhoneUIController.cs` (resto ~3947 líneas), `PhoneUIController.Apps.cs`, `PhoneUIController.BookMockup.cs`, `PhoneUIController.Milagros.cs`, `PhoneUIController.Missions.cs`, `PhoneUIController.Multijugador.cs`, `PhoneUIController.RecipeBook.cs`, `PhoneUIController.SecretClues.cs`, `PhoneMessageUI`, `PreservationUI`, `RadioUI`, `RecipeBookPresentationSO`, `RecipeMasteryUI`, `RecipeUI`, `StoryDetailUI`, `TableOrderNotesUI`, `CharacterCardUI`, `DaySummaryUI`, `DayNightClockUI`, `CustomerPatienceCountdownUI`, `EscapeRouter`, `FloatingText`, `FloatingTextManager`, `InGameMusicJukeboxUI`, `UIScrollHelper`, `UIInputFocusGuard`, `MicrowaveUI`, `NPCConversationDialogueUI`, `NarrativeBubbleUI`, `Multiplayer/CoopSessionHUD.cs`, `Multiplayer/RecipeTradingUI.cs`, `KitchenReferenceLayout.cs`, `KitchenReferenceGraphic.cs`, `JuicyButton.cs`, `MainMenuJuiceController.cs`, `MainMenuVisualController.cs`, `FoodUIBounce.cs`, `SafeAreaController`, `SafeAreaFitter`, `ProductCardLayout`, `UIDesignTheme`, `UIFontHelper`, `VirtualJoystick`.

**Nota:** Este reporte cubre únicamente los archivos inspeccionados hasta el momento. Los archivos pendientes podrían contener hallazgos adicionales.

---

## 7. Conclusión

Se auditó la interfaz de usuario visible al jugador en los archivos inspeccionados de `Assets/_Projet/Scripts/UI`. Se confirmaron **6 hallazgos**, todos de la categoría **(a) inglés que ve el jugador**, relacionados con el término `"Chef"` (5 veces) y `"Info"` / `"XP"` (1 vez cada uno). No se encontraron textos en español sin tilde/ñ ni errores ortográficos obvios en el alcance revisado. No se modificó ningún archivo fuente.
