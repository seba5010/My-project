# QA_PROGRESION — Auditoria de Progresion del Restaurante

**Fecha:** 2026-12-23
**Alcance:** `ProgressionManager`, fuentes de XP, evento `OnLevelUp`, desbloqueo de recetas y muebles por nivel, limite de clientes en niveles 1 y 2, persistencia de nivel/XP y barra de XP en HUD.
**Restricciones respetadas:** No se ejecuto Unity; no se modificaron `SaveData`, curva de XP, recompensas, `Customers/`, `Workers/`, `Farming/`, archivos de radio/musica ni `PhoneUIController`.

---

## 1. Hallazgos y Correcciones Aplicadas

### 1.1 Tope de nivel 50 y `OnLevelUp` unico en subidas multiples (`ProgressionManager.cs`)
- **Problema encontrado:**
  1. `ProgressionManager.AddExperience(int amount)` no tenia tope maximo de nivel (`MaxLevel = 50`), permitiendo superar el nivel 50 al acumular XP suficiente.
  2. `OnLevelUp()` (`GameEvents.TriggerLevelUp(currentLevel)`) se invocaba **dentro** del bucle `while (currentExperience >= xpRequired)`, disparando `OnLevelUp` multiples veces cuando se ganaba mucha XP de golpe (por ejemplo al saltar de nivel 1 a nivel 4).
  3. `ProgressionManager` solo leia `SaveManager.CurrentSave` en `Start()`, sin suscribirse a `SaveManager.OnLoadGame` ni `SaveManager.OnSaveGame`, lo que podia desincronizar nivel/XP ante cargas posteriores a `Start()`.
- **Correccion minima aplicada en `Assets/_Projet/Scripts/Progression/ProgressionManager.cs`:**
  - Se agrego `public const int MaxLevel = 50;` sin alterar la formula de `GetExperienceRequiredForLevel(int level)` (nivel 1: 180, nivel 2: 415, nivel 3: 720, nivel 4: 1095, nivel 5: 1540...).
  - En `AddExperience`, el bucle de subida se detiene al alcanzar `MaxLevel` (`50`) y acota `currentExperience` al maximo de nivel 50 para evitar desbordamiento visual.
  - Se movio `OnLevelUp()` fuera del `while`, disparandolo **una sola vez** al finalizar el calculo si `currentLevel > startLevel`, con el nivel final alcanzado.
  - Se agrego suscripcion segura a `SaveManager.OnLoadGame` y `SaveManager.OnSaveGame` (con desuscripcion en `OnDestroy`) y saneamiento `Mathf.Clamp(save.level, 1, MaxLevel)` / `Mathf.Max(0, save.experience)` al hidratar.

---

## 2. Verificacion por Subsistema

1. **Curva de XP (`ProgressionManager.GetExperienceRequiredForLevel`):**
   - Intacta: `180 + step * 200 + step * step * 35` (`step = level - 1`, nivel <= 1 devuelve 180).
2. **Fuentes de XP:**
   - **Platos servidos:** `CustomerController` (`Assets/_Projet/Scripts/Customers/CustomerController.cs:2027, 2034`) llama `EconomyManager.Instance.AddExperience(orderedDish.experienceReward + masteryXPBonus)` y `bonusXP`, que delega a `ProgressionManager.Instance.AddExperience(...)`.
   - **Misiones:** `QuestManager` (`Assets/_Projet/Scripts/Managers/QuestManager.cs:1439`) llama `EconomyManager.Instance.AddExperience(q.questData.rewardXP)`.
   - **Expansiones:** `ExpansionManager` (`Assets/_Projet/Scripts/Managers/ExpansionManager.cs:206`) llama `ProgressionManager.Instance.AddExperience(exp.rewardXP)`.
   - **Otras fuentes:** `CookingStation`, `CraftingStation`, `ApplianceWorkstation`, `PreservationManager`, `RecipeExperimentService`, `TutorialManager`, `PlantWateringFunction`.
   - *Nota:* `SeasonManager.cs:272` dispara `GameEvents.TriggerExperienceGained(evt.xpReward)` hacia el sistema de capitulos (`ChapterEventBridge` -> `Chapter11_ProgresionFinal`) sin pasar por `ProgressionManager.AddExperience`; se documenta como comportamiento de campana sin modificar `SeasonManager`.
3. **Desbloqueo de recetas y muebles por nivel:**
   - **Recetas (`RecipeManager.cs`):** `OnPlayerLevelUp(int newLevel)` recorre `allRecipes` y desbloquea toda receta `Automatico` no oculta cuya validacion `CanUnlockRecipe` pase (`GetEffectivePlayerLevel() >= recipe.unlockLevel` y prerrequisitos de maestria). Al recibir un solo `OnLevelUp(N)` tras subir varios niveles, desbloquea correctamente todos los niveles intermedios hasta `N`.
   - **Muebles (`BuildUI.cs` / `BuildManager.cs`):** `BuildUI.PopulateCatalog()` filtra `Disponibles` con `item.unlockLevel <= curLvl` y ordena bloqueados al final; `BuildManager.TryPlaceOrBuy` bloquea la compra si `selectedFurniture.unlockLevel > currentLevel`.
4. **Maximo 2 clientes en niveles 1 y 2 (`CustomerManager.cs`):**
   - `CustomerManager.SpawnLimit` (`Assets/_Projet/Scripts/Managers/CustomerManager.cs:556-563`) devuelve `level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers`.
   - Tanto `CreateSingleCustomerInstance` como `TrySpawnCustomerParty` validan `CanAdmitCustomers(count)` (`count <= SpawnLimit - ActiveCustomerCount`), garantizando maximo 2 clientes simultaneos en niveles 1 y 2.
5. **Persistencia de nivel y XP (`SaveData.cs` / `SaveManager.cs` / `ProgressionManager.cs`):**
   - `SaveData.level` (default `1`) y `SaveData.experience` (default `0`) persisten y se restauran al iniciar o recargar (`OnLoadGame` / `OnSaveGame` + `SyncToSave`).
   - `SaveManager` marca sucio el guardado ante `GameEvents.OnExperienceChanged` y `GameEvents.OnLevelUp`.
6. **Barra de XP en el HUD (`HUDController.cs`):**
   - `HUDController` se suscribe a `GameEvents.OnExperienceChanged += UpdateXP` en `RegisterEvents()` y sincroniza el estado inicial en `Start()`.
   - `UpdateXP(currentXP, currentLevel)` actualiza `levelText` (`"Nivel {currentLevel}"`), `xpSlider` (`minValue = 0`, `maxValue = requiredXP`, `value = currentXP`) y `xpText` (`"{currentXP} / {requiredXP} XP"`).

---

## 3. Pruebas Agregadas y Estado de Ejecucion

- **Archivo de prueba EditMode creado:**
  `Assets/_Projet/Scripts/Core/Editor/QaProgresionEditModeTests.cs`
  - `ProgressionManager_Curve_And_MaxLevel50`
  - `ProgressionManager_MultiLevelUp_FiresOnLevelUpOnce`
  - `ProgressionManager_SaveAndReload_PreservesLevelAndXP`
  - `RecipeManager_MultiLevelUp_UnlocksAllIntermediateRecipes`
  - `BuildUI_Catalog_RespectsUnlockLevel`
  - `HUDController_XPBar_DisplaysCorrectLevelAndXP`
  - `CustomerManager_Levels1And2_MaxTwoCustomers`
- **Estado de ejecucion:** No ejecutado (por instruccion explicita de no ejecutar Unity en esta tarea).

---

## 4. Pendientes / Observaciones para Otros Agentes

- `SeasonManager.cs:272`: emite `GameEvents.TriggerExperienceGained(evt.xpReward)` para progreso de capitulos (`Chapter11_ProgresionFinal`), pero no llama a `ProgressionManager.AddExperience`. Si los eventos estacionales deben otorgar XP al nivel del restaurante, debera conectarse en el modulo correspondiente.
- `PhoneUIController.ShowProfile()` (`Assets/_Projet/Scripts/UI/PhoneUIController.cs:3177-3181`): lee `CurrentLevel`, `CurrentExperience` y `GetExperienceRequiredForLevel(level)` correctamente para la vista de perfil (no editado por restriccion de alcance).
