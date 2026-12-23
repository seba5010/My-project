# QA_TEL_MISIONES_RECETARIO — Auditoría de Misiones y Recetario del Teléfono

**Fecha:** 2026-12-22
**Agente:** Antigravity (Gemini Hydrogen Medium)
**Alcance permitido:**
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaTelMisionesRecetarioEditModeTests.cs` (nuevo)
- Lectura de referencia: `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `Assets/_Projet/Scripts/UI/PhoneUIController.BookMockup.cs`, `Assets/_Projet/Scripts/Managers/QuestManager.cs`, `Assets/_Projet/Scripts/Core/CityAccessConfig.cs`, `Assets/_Projet/Scripts/UI/UIFontHelper.cs`.

---

## 1. Resumen de Verificación por Requisito

| Criterio | Estado inicial | Resultado tras corrección |
|---|---|---|
| Móvil apaisado (`2400x1080`, `1280x720`) y PC | `ApplySafeArea()` escala el chasis `480x960` dentro de `Screen.safeArea` sin distorsionar el ancho virtual `400` de `screenContent`. | Verificado OK (`PhoneUIController.cs:468-502`). |
| Pestañas `En Curso` (`Historia`), `Completadas` (`Hechas`) y `Comerciantes` >= 14 pt sin cortar | `Pill_Comerciantes` tenía `flexibleWidth = 1.35f` (~117 px) y `minHeight = 36f`, con riesgo de envolver/cortar la palabra `"Comerciantes"` a 14-15 pt; varias etiquetas de racha, beneficios y recompensa tenían `preferredHeight = 20` con texto de 2 líneas. | **Corregido** en `PhoneUIController.Missions.cs`. |
| Botón `Cobrar` sin doble cobro y con refresco | `QuestManager.CompleteQuest` es idempotente, pero el listener UI no tenía guardia local ni deshabilitaba `Button.interactable`, ni llamaba `RefreshBadge()` tras cobrar. | **Corregido** en `PhoneUIController.Missions.cs`. |
| Misiones de mapa de ciudad bloqueadas no aparecen como cobrables | `GetClaimableMissionsCount`, `ShowMissions` y `CreateMissionItemCard` solo consultaban `QuestManager.IsReadyToClaim(q)` sin filtrar `IsCityBoundDailyQuest` cuando `IsCityAccessLockedForPhone()` es `true`. | **Corregido** con `CanClaimMissionInPhone` en `PhoneUIController.Missions.cs`. |
| Recetario con iconos sin cuadros blancos | `ApplyIconSprite` deshabilita `Image` si `sprite == null`; faltaba `LoadRecipeBookResources()` en `ShowRecipeBook()` si se invocaba antes de `Awake`/`LoadResources()`. | **Corregido** en `PhoneUIController.RecipeBook.cs`. |
| Recetas bloqueadas con nivel o estación requerida claro | En filas bloqueadas no secretas solo decía `"Pendiente · nivel X"` (sin estación) y en `ShowRecipeBookPage` bloqueada faltaba la estación requerida. | **Corregido** en `PhoneUIController.RecipeBook.cs`. |
| Scroll con `RectMask2D` | `BuildUI` agrega `RectMask2D` al viewport y `ShowMissions` lo refuerza; `ShowRecipeBook` no lo reforzaba ni aseguraba `EnsureUIBuilt()`. | **Corregido** en `PhoneUIController.RecipeBook.cs`. |
| Volver atrás sin quedar en pantalla vacía | `NavigateBack()` vuelve de `RecetaPagina`/`RecetarioLaboratorio` a `ShowRecipeBook()` y de ahí a `ShowHome()`; faltaba botón de retorno al inicio cuando `recipes.Count == 0` y guardia `EnsureUIBuilt()`. | **Corregido** en `PhoneUIController.RecipeBook.cs`. |
| Listas que no se recrean cada frame | `Update()` solo actualiza reloj, fade y `View.Paquetes` (cada 1 s); `ShowMissions` y `ShowRecipeBook` solo se llaman por eventos de UI. | Verificado OK (`PhoneUIController.cs:508-555`). |

---

## 2. Hallazgos Detallados (`archivo:línea`) y Correcciones

### A. `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`

1. **Filtro de cobro para misiones de mapa de ciudad bloqueadas (`PhoneUIController.Missions.cs:88-105`, `:210`, `:274`, `:650`)**
   - **Hallazgo:** `GetClaimableMissionsCount`, `ShowMissions` (conteo `claimableCount` y ordenamiento) y `CreateMissionItemCard` (`canClaim`) dependían únicamente de `QuestManager.IsReadyToClaim(q)`. Si una misión diaria ligada a la ciudad (`QuestManager.IsCityBoundDailyQuest`) figuraba con progreso completo mientras `IsCityAccessLockedForPhone()` era verdadero, aparecía como `¡Lista!` con botón `Cobrar` y sumaba al badge.
   - **Corrección:** Se agregó `CanClaimMissionInPhone(QuestManager questMgr, ActiveQuest quest)` (que devuelve `false` si `IsCityAccessLockedForPhone() && QuestManager.IsCityBoundDailyQuest(quest.questData)`) y se aplicó en `GetClaimableMissionsCount`, `ShowMissions`, `CreateMissionItemCard` y el callback de `Cobrar`. Si la misión está bloqueada por ciudad, su insignia muestra `Ciudad bloqueada`.

2. **Pestaña `Comerciantes` y alturas de etiquetas a >= 14 pt (`PhoneUIController.Missions.cs:224-239`, `:395-400`, `:488`, `:570-585`, `:654`, `:744`)**
   - **Hallazgo:** `MissionsFilterTabs` tenía altura `48` con `minHeight = 36f` en las píldoras y `flexibleWidth = 1.35f` para `Comerciantes` (~117 px en ancho `400`), ajustado al límite para 12 caracteres a 14-15 pt. Además, `subNote` en `CreateDailyStreakCard`, las etiquetas de `CreateMerchantBenefitsSection` y `RewardLabel` en `CreateMissionItemCard` tenían `preferredHeight = 20` (truncando la segunda línea si envolvían).
   - **Corrección:** Ampliado `MissionsFilterTabs` a `52` px (`minHeight = 42f`) y `Comerciantes` a `flexibleWidth = 1.48f`; ampliadas las alturas de `DailyStreakCard` (`144`, `subNote` `40`), `MerchantBenefitCard` (`112/142`, etiquetas `26/28`) y `RewardLabel` (`36`, `cardHeight` +16).

3. **Guardia anti doble toque y refresco inmediato en `Cobrar` (`PhoneUIController.Missions.cs:768-785`)**
   - **Hallazgo:** El botón `Cobrar` no bloqueaba `interactable` ni tenía guardia local ante doble invocación en el mismo frame, y no llamaba a `RefreshBadge()` tras completar la misión.
   - **Corrección:** Agregada guardia `claimTriggered`, deshabilitación de `claimButton.interactable = false` al pulsar, revalidación con `CanClaimMissionInPhone` y llamada a `RefreshBadge()` junto con `QuestHUDTrackerUI.Instance.RefreshDisplay()` antes de `ShowMissionRewardSummary`.

### B. `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`

1. **Inicialización segura, carga de sprites y `RectMask2D` (`PhoneUIController.RecipeBook.cs:45-55`, `:205`, `:335`)**
   - **Hallazgo:** `ShowRecipeBook`, `ShowRecipeBookPage` y `ShowRecipeBookExperiment` no llamaban `EnsureUIBuilt()` si `screenContent == null`, y `ShowRecipeBook` no llamaba `LoadRecipeBookResources()` ni verificaba `RectMask2D` en `contentScroll.viewport`.
   - **Corrección:** Agregado `if (screenContent == null) EnsureUIBuilt();` en los tres métodos, `LoadRecipeBookResources()` cuando falten sprites base y verificación de `RectMask2D` en `contentScroll.viewport`.

2. **Nivel y estación requerida claros en recetas bloqueadas (`PhoneUIController.RecipeBook.cs:99-135`, `:280-294`)**
   - **Hallazgo:** `MissingStationRequirement` retorna `null` cuando la receta no está desbloqueada, por lo que en `CreateBookRecipeRow` las recetas bloqueadas no secretas solo mostraban `"Pendiente · nivel X"` sin estación; en `ShowRecipeBookPage` tampoco se mostraba la estación requerida.
   - **Corrección:** En `CreateBookRecipeRow`, las recetas bloqueadas no secretas muestran `"Bloqueada · Nivel {n} · {estación}"` (con altura `110` / etiqueta `40`) y las secretas con nivel > 1 muestran `"Pistas y fragmentos · Nivel {n}"`. En `ShowRecipeBookPage`, cuando `!known && !secret`, se muestra `"Nivel mínimo: {n}\nEstación requerida: {estación}"`.

3. **Botón de retorno cuando la sección del recetario está vacía (`PhoneUIController.RecipeBook.cs:84-92`)**
   - **Hallazgo:** Cuando `recipes.Count == 0` (por ejemplo en `Favoritas` vacía), `ShowRecipeBook()` retornaba sin botón inferior de retorno al inicio del teléfono.
   - **Corrección:** Agregado `CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);` tanto en la rama vacía como al pie del listado.

---

## 3. Pruebas EditMode y Verificación

- **Archivo nuevo:** `Assets/_Projet/Scripts/Core/Editor/QaTelMisionesRecetarioEditModeTests.cs` (`[Category("VDC_QA_TEL_MISIONES_RECETARIO")]`), con 5 pruebas:
  1. `MissionsTabs_EnCurso_Completadas_Comerciantes_HaveMin14Pt`
  2. `ClaimButton_DoubleTap_OnlyClaimsOnceAndRefreshes`
  3. `CityLockedQuest_IsNotClaimableInPhoneMissions`
  4. `RecipeBook_LockedRecipe_ShowsLevelAndStation_NoWhiteSquare_AndRectMask2D`
  5. `RecipeBook_NavigateBack_NeverLeavesEmptyScreen`
- **Unity EditMode/PlayMode:** `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática de llaves (`{` / `}`):** `PASS` (`diff = 0`) en los 3 archivos C# tocados.
