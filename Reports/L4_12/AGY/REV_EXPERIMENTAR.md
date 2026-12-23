# REV_EXPERIMENTAR (L4_12 / AGY)

## Alcance

- Revisados: `Assets/_Projet/Scripts/Discovery/RecipeExperimentEvaluator.cs`, `Assets/_Projet/Scripts/Discovery/RecipeExperimentService.cs`, `Assets/_Projet/Scripts/Discovery/RecipeExperimentUI.cs`, `Assets/_Projet/Scripts/Discovery/SaveData_Experimentation.cs`.
- Contexto verificado (solo lectura): `RecipeManager.cs`, `InventoryManager.cs`, `SaveManager.cs`, `SaveData.cs`, `RecipeSO.cs`, `IngredientSO.cs`, pruebas existentes `RecipeExperimentEditModeTests.cs`, `RecipeExperimentAssetSetup.cs`, usos en `CookStationUI.cs` / `QuestManager.cs`.
- No ejecuté Unity (por restricción). No toqué `Save/`, `HelperIntroDialogUI.cs`, `WorkerManager.cs`, escenas, arte, QuestSO original ni fórmulas de precios/tiempos.
- Solo edité archivos de experimentación (fuera de Editor) y agregué una prueba EditMode nueva.

## Hallazgos verificados

### 1) Corregido — receta ya conocida podía reportarse como fallo en vez de "ya aprendida"

- **Archivo/líneas:** `Assets/_Projet/Scripts/Discovery/RecipeExperimentEvaluator.cs:108-123` (orden de evaluación antes del fix).
- **Evidencia:** el evaluador comprobaba `isUnlocked` al final, después de los gates de nivel (`MasaAmorfa`), técnica (`Quemado/Crudo`) y maestría (`PlatoImperfecto`). Con ingredientes que coincidían con una receta ya desbloqueada, una técnica incorrecta o un nivel insuficiente devolvía un fallo engañoso en lugar de `YaConocida`.
- **Impacto real:** violaba el requisito "una receta ya conocida no se redescubre ni se anuncia como nueva" en la experiencia de feedback (el servicio no la redescubría, pero el mensaje/salida era de fallo).
- **Fix mínimo:** mover la comprobación `isUnlocked -> YaConocida` justo después de identificar la receta candidata por ingredientes y antes de los gates de nivel/técnica/maestría (`RecipeExperimentEvaluator.cs:108-131`).

### 2) Verificado sin cambio — consumo de ingredientes y coherencia de mensaje

- **Archivo/líneas:** `Assets/_Projet/Scripts/Discovery/RecipeExperimentService.cs:192-205,238-240`.
- **Comprobación:** no se consumen insumos en selección vacía (`SinIngredientes`), inventario insuficiente (`HasIngredients` falla), ni en precondición de estación/técnica inválida (`IsTechniqueAllowedForStation` devuelve antes de consumir, `RecipeExperimentService.cs:154-175`). Cuando la evaluación procede, se consume una sola vez con `ConsumeIngredients(offered)` y se marca `evaluated.consumed = true`; la UI añade "(Insumos consumidos)" solo si `result.consumed` (`RecipeExperimentUI.cs:514-524`).
- **Combinación inválida:** `MezclaExtrana` se evalúa como sin match (`RecipeExperimentEvaluator.cs:92-104`) y, según diseño actual, consume la selección e intenta entregar material de fallo reutilizable (`RecipeExperimentService.cs:245-256`); el mensaje es claro ("La combinación no corresponde a una receta descubierta."). No hay pérdida "de todo" el inventario, solo la selección intentada.

### 3) Verificado sin cambio — bloqueo por nivel / no descubrimiento de recetas superiores

- **Archivo/líneas:** `Assets/_Projet/Scripts/Discovery/RecipeExperimentEvaluator.cs:112-118`.
- **Comprobación:** el gate usa `Math.Max(target.unlockLevel, target.minExperimentLevel)` y devuelve `MasaAmorfa` con mensaje que indica el nivel requerido. El servicio además pasa `satisfiesMastery` = `CanUnlockRecipe` (`RecipeExperimentService.cs:197-199`), por lo que prerequisitos de maestría también bloquean el descubrimiento.

### 4) Verificado sin cambio — descubrimiento válido y persistencia

- **Archivo/líneas:** `RecipeExperimentEvaluator.cs:92-131`; `RecipeExperimentService.cs:206-239`; `RecipeManager.cs:320-330,825-831`.
- **Comprobación:** un match válido (ingredientes exactos + modo experimental + nivel + técnica + maestría) devuelve `Descubierta`; el servicio desbloquea con `RecipeManager.UnlockRecipe(...)` (que sincroniza a save) y llama `SaveManager.MarkDirty()`. Los registros de experimentación se guardan en `SaveData.experimentRecords` (`SaveData_Experimentation.cs`) y se normalizan en carga (`SaveData.NormalizeCollections()`). No se otorga maestría de servicio por descubrir.
- **Carga:** `RecipeManager.LoadUnlockedRecipes()` recarga desde save y mantiene recetas ya desbloqueadas; no auto-desbloquea recetas experimentales.

### 5) Verificado sin cambio — no re-descubrimiento

- **Archivo/líneas:** `RecipeExperimentEvaluator.cs:109-111` (nuevo), `RecipeExperimentService.cs:218-228`.
- **Comprobación:** si `isUnlocked` es true, el resultado es `YaConocida`; el servicio no llama `UnlockRecipe` en ese caso y no entrega XP de primera pista.

## Pruebas EditMode añadidas

- `Assets/_Projet/Scripts/Core/Editor/RecipeExperimentAuditEditModeTests.cs`
  - `RecetaConocida_ConTecnicaIncorrecta_ReportaYaConocida_NoFallo`
  - `RecetaConocida_ConNivelInsuficiente_ReportaYaConocida_NoMasaAmorfa`
  - `RecetaConocida_NoSeRedescubreAunqueCumplaTodo`
  - `CombinacionInvalida_DevuelveMezclaExtranaConMensajeClaro`
  - `RecetaDeNivelSuperior_BloqueaDescubrimiento`
  - `CombinacionValida_NoConocida_DescubreReceta`
  - `SeleccionVacia_NoDescubreNiConfunde`

## Pendientes / no tocados (fuera de alcance)

- No pude ejecutar EditMode tests en Unity desde este entorno (restricción explícita).
- No modifiqué `Assets/_Projet/Scripts/Save/` ni `SaveData.cs` (había otro agente). La persistencia usada por experimentación ya existe vía `SaveData_Experimentation.cs` (partial) y `SaveData.NormalizeCollections()`; no detecté bug real que requiriera tocar Save.
- No modifiqué UI/escena de wiring fuera de los scripts de experimentación; el botón Experimentar abre `RecipeExperimentUI.OpenForStation(...)` desde `CookStationUI` (verificado por lectura).
- El guard de cooldown/procesamiento usa outcome `InventarioInsuficiente` con mensaje claro (`RecipeExperimentService.cs:179-181`): no lo cambié por ser cosmético/semántico y para evitar tocar contratos de enum guardados por entero.
