# REV_DEEPSEEK — revisión de cambios dejados por DeepSeek

**Fecha:** 2026-12-19  
**Alcance:** revisión SOLO LECTURA de los archivos solicitados + cruce con logs/prompts de DeepSeek.  
**Fuentes revisadas:** `Reports/L1_04/oc_SERVICIO_E2E_DS.log`, `Reports/L1_04/oc_FIX_RECETAS2.log`, `Reports/Dispatch/dsh/SERVICIO_E2E_DS.txt`, `Reports/Dispatch/dsh/FIX_RECETAS2.txt`.

## Resumen ejecutivo

- **SERVICIO_E2E_DS:** DeepSeek no completó la tarea (log termina en `Free usage limit reached`). El único cambio de código propio visible en el log fue en `SaveManager.cs` (normalización de `waitingDiners`). No creó el runner `ServicioE2E`, no creó `Reports/L4_12/AGY/SERVICIO_E2E.md` y no aplicó los arreglos funcionales pedidos por el prompt.
- **FIX_RECETAS2:** DeepSeek sí aplicó cambios en `RecipeManager.cs`, `RecipeMasteryManager.cs`, `QuestManager.cs`, `PhoneUIController.Missions.cs`, `MerchantBenefitsService.cs`, `SecretRecipeClueSO.cs`, `ProductionContracts.cs` y además tocó (fuera de la lista solicitada) `PhoneUIController.RecipeBook.cs` y `PhoneUIController.cs`. También existe `Core/Editor/Recetas2EditModeTests.cs` en disco. No hay evidencia en log de que escribiera `Reports/L4_12/AGY/FIX_RECETAS2.md`.
- **Compilación C# (inspección estática):** no encontré errores de sintaxis evidentes (llaves/paréntesis balanceadas en los archivos revisados) ni miembros/namespaces claramente inexistentes en los cambios inspeccionados (`SaveManager.ExistingInstance/OnLoadGame/CurrentSave`, `CityAccessConfig.IsCityAccessAllowed/SetOverrideForTests/ClearOverrideForTests`, `SaveData.NormalizeCollections`, `RecipeSO`/`QuestSO` campos usados, `Resources.Load/LoadAll`). Riesgo principal: cobertura incompleta de R8/R10 y un fallback de R5 que aún puede devolver receta oculta en casos no mapeados.

## Por archivo (lista solicitada)

### 1) `Assets/_Projet/Scripts/Save/SaveManager.cs`
- **Qué cambió (DeepSeek, visible en log SERVICIO_E2E):** agregó normalización defensiva en `NormalizeCollections(SaveData data)`.
  - `Save/SaveManager.cs:889` añade `if (data.waitingDiners == null) data.waitingDiners = new List<WaitingDinerSaveEntry>();`
- **Estado:** cambio pequeño y completo en sí mismo; consistente con el resto de normalizaciones de `NormalizeCollections`.
- **Errores/bugs encontrados:**
  - **[Bajo / inconsistencia de normalización]** `SaveData.NormalizeCollections()` no normaliza `waitingDiners` (ni `tableServings`/`surfaceSlotHosts`) mientras `SaveManager.NormalizeCollections()` sí. Hoy hay dos métodos con el mismo propósito.
    - Evidencia: `Save/SaveManager.cs:889-891` normaliza `waitingDiners/tableServings/surfaceSlotHosts`; `Save/SaveData.cs:536-579` no incluye esos campos.
    - Impacto: si algún flujo usa `SaveData.NormalizeCollections()` (hay usos en tests y puede haber futuros), un save viejo con `waitingDiners == null` podría dejar null y disparar NRE aguas abajo.
    - **Corrección exacta propuesta:** en `Assets/_Projet/Scripts/Save/SaveData.cs`, dentro de `NormalizeCollections()`, agregar junto a las otras listas de cocina/servicio:
      ```csharp
      if (tableServings == null) tableServings = new List<TableServingSaveEntry>();
      if (surfaceSlotHosts == null) surfaceSlotHosts = new List<SurfaceSlotHostSaveEntry>();
      if (waitingDiners == null) waitingDiners = new List<WaitingDinerSaveEntry>();
      ```
- **Pendiente (de la tarea SERVICIO_E2E, no hecho por DeepSeek):** no hay runner E2E nuevo, no hay fixes de servicio/cobro/mesas sucias/guardado a mitad de servicio, no hay informe `Reports/L4_12/AGY/SERVICIO_E2E.md`. La tarea quedó inconclusa.

### 2) `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- **Qué cambió (FIX_RECETAS2):** suscripción a recarga de save y cálculo de nivel efectivo para evitar carrera de Start (R8/QG-13).
  - `RecipeManager.cs:29` agrega `boundSaveManager`.
  - `RecipeManager.cs:55` llama `BindSaveManager()` en `Start()`.
  - `RecipeManager.cs:61` desuscribe en `OnDestroy()`.
  - `RecipeManager.cs:66-90` agrega `ResolveSaveManager/BindSaveManager/UnbindSaveManager/HandleSaveLoaded`.
  - `RecipeManager.cs:92-106` agrega `GetEffectivePlayerLevel()` (max entre save y `ProgressionManager`).
  - `RecipeManager.cs:143` usa `GetEffectivePlayerLevel()` en `CanUnlockRecipe`.
- **Estado:** parcial/funcional para el caso principal, pero no cubre todos los puntos de uso del nivel.
- **Errores/bugs encontrados:**
  - **[Medio / R8 incompleto]** `IsRecipeOrderable` sigue calculando nivel con la lógica inline antigua y no usa `GetEffectivePlayerLevel()`.
    - Evidencia: `RecipeManager.cs:336` usa `Progression.ProgressionManager.Instance != null ? ... : save?.level ?? 1` (no toma el máximo save+progresión de forma unificada con el fix).
    - Impacto: en una carrera de carga/Start, una receta de craft podría evaluarse con nivel 1 aunque el save tenga nivel mayor (o viceversa según orden), afectando disponibilidad de pedidos/menú.
    - **Corrección exacta propuesta:** reemplazar la línea 336 por:
      ```csharp
      int level = GetEffectivePlayerLevel();
      ```
  - **[Bajo / consistencia]** `HandleSaveLoaded(SaveData save)` ignora el parámetro `save` y recarga desde `SaveManager.Instance.CurrentSave` (`RecipeManager.cs:86-90`). No rompe hoy, pero pierde la fuente explícita del evento.
    - **Corrección exacta propuesta:** usar `save` como fuente (o al menos validar null y pasar a una sobrecarga). Ejemplo mínimo:
      ```csharp
      private void HandleSaveLoaded(SaveData save)
      {
          if (!IsInitialized) return;
          LoadUnlockedRecipes();
      }
      ```
      y dentro de `LoadUnlockedRecipes()` leer de `ResolveSaveManager()?.CurrentSave ?? saveManager?.CurrentSave` (requiere pequeño refactor) o aceptar el parámetro en una variante interna.
- **Pendiente (FIX_RECETAS2):** validar/ajustar otros consumidores de nivel si aplica (el test agregado cubre R8/QG-13 base, pero no este camino de `IsRecipeOrderable`).

### 3) `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs`
- **Qué cambió (FIX_RECETAS2):** rehidratación al cargar save y reevaluación de desbloqueos dependientes de maestría (QG-13).
  - `RecipeMasteryManager.cs:54` agrega `boundSaveManager`.
  - `RecipeMasteryManager.cs:71` desuscribe en `OnDestroy()`.
  - `RecipeMasteryManager.cs:78` llama `BindSaveManager()` en `Start()`.
  - `RecipeMasteryManager.cs:81-106` agrega `Resolve/Bind/Unbind/HandleSaveLoaded`.
  - `RecipeMasteryManager.cs:147-150` al final de `LoadFromSaveData()` llama `RecipeManager.Instance?.EvaluateMasteryUnlocks()`.
- **Estado:** completo para el objetivo QG-13 descrito.
- **Errores/bugs encontrados:**
  - **[Bajo / orden de eventos]** Dependencia implícita del orden de suscriptores `OnLoadGame`: si `RecipeMasteryManager` reevalúa antes y `RecipeManager` recarga después (limpiando/reconstruyendo), la secuencia igual termina bien porque `RecipeManager.LoadUnlockedRecipes()` recalcula auto-unlocks con maestría ya hidratada; pero es frágil. No observé bug determinista en código actual.
    - Evidencia: `RecipeMasteryManager.cs:105` + `150` y `RecipeManager.cs:86-90` + `108-136`.
    - **Corrección exacta sugerida (hardening):** hacer que `RecipeManager.HandleSaveLoaded` también llame `EvaluateMasteryUnlocks()` después de `LoadUnlockedRecipes()` (o extraer un método `ReloadFromSaveAndEvaluate()` usado por ambos).
- **Pendiente:** ninguno bloqueante para QG-13.

### 4) `Assets/_Projet/Scripts/Managers/QuestManager.cs`
- **Qué cambió (FIX_RECETAS2, R5):** evita entregar recompensas de recetas ocultas en V1 redirigiendo a gemela visible.
  - `QuestManager.cs:1213-1217` en `CompleteQuest`: usa `ResolveVisibleRecipeReward(...)` antes de `UnlockRecipe`.
  - `QuestManager.cs:1253-1288` agrega `HiddenRecipeRewardRedirects` y `ResolveVisibleRecipeReward(RecipeSO reward)`.
  - `QuestManager.cs:1304-1314` en `BuildArcCompletionCornerMessage`: usa la recompensa visible para el texto.
- **Estado:** completo para el caso conocido (`rec_mote_con_huesillos` -> `rec_mote_huesillos`) y con fallback por nombre.
- **Errores/bugs encontrados:**
  - **[Medio / R5 edge case]** si la recompensa es `hiddenInV1` y no hay mapeo ni match por nombre visible, el método devuelve la receta oculta original.
    - Evidencia: `QuestManager.cs:1287` `return reward;`.
    - Impacto: una futura misión con recompensa oculta no mapeada volvería a desbloquear una receta que el contrato V1 considera oculta.
    - **Corrección exacta propuesta:** devolver `null` (o la mejor alternativa visible) y loggear warning cuando no se pueda resolver a visible:
      ```csharp
      Debug.LogWarning($"[QuestManager] Recompensa de receta oculta sin equivalente visible: {reward.recipeID}");
      return null;
      ```
      (y mantener el `null-check` ya existente en `CompleteQuest`).
- **Pendiente:** confirmar que no existan otras recompensas `hiddenInV1` en quests además del caso cubierto (requiere auditoría de assets; DeepSeek no la reportó).

### 5) `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`
- **Qué cambió (FIX_RECETAS2, R5 UI):** el resumen de recompensa muestra la receta visible resuelta.
  - `PhoneUIController.Missions.cs:460-466` resuelve `visibleReward` con `QuestManager.ResolveVisibleRecipeReward(...)` y muestra `visibleReward.recipeName`.
- **Estado:** completo y consistente con QuestManager.
- **Errores/bugs encontrados:**
  - **[Bajo / defensivo]** no hay null-check explícito de `visibleReward` antes de acceder a `recipeName` (`PhoneUIController.Missions.cs:463-465`). Con la implementación actual no debería ser null porque la entrada está guardada por `questData.unlockedRecipeReward != null` y `ResolveVisibleRecipeReward` devuelve no-null en rutas conocidas; solo sería riesgoso si se cambia ResolveVisibleRecipeReward para devolver null.
    - **Corrección exacta propuesta (si se adopta el fix de null en QuestManager):**
      ```csharp
      RecipeSO visibleReward = QuestManager.ResolveVisibleRecipeReward(questData.unlockedRecipeReward);
      if (visibleReward != null)
          AddLabel(card, "Receta desbloqueada: " + visibleReward.recipeName,
              15, TextAnchor.MiddleCenter, DarkText, true, 28);
      ```
- **Pendiente:** nada funcional adicional.

### 6) `Assets/_Projet/Scripts/NPC/MerchantBenefitsService.cs`
- **Qué cambió (FIX_RECETAS2, R5):** la ficha de beneficio del arco usa la recompensa visible resuelta.
  - `MerchantBenefitsService.cs:265-270` usa `QuestManager.ResolveVisibleRecipeReward(closingQuest.unlockedRecipeReward)` y toma `recipeID/recipeName` del resultado.
- **Estado:** completo y consistente.
- **Errores/bugs encontrados:**
  - **[Bajo / defensivo]** mismo patrón que UI: asume `visibleReward` no null (`MerchantBenefitsService.cs:266-269`).
    - **Corrección exacta propuesta (si ResolveVisibleRecipeReward pasa a devolver null en fallback):**
      ```csharp
      RecipeSO visibleReward = QuestManager.ResolveVisibleRecipeReward(closingQuest.unlockedRecipeReward);
      if (visibleReward != null)
      {
          info.arcRecipeID = visibleReward.recipeID;
          info.arcRecipeName = string.IsNullOrWhiteSpace(visibleReward.recipeName)
              ? visibleReward.recipeID
              : visibleReward.recipeName;
      }
      ```
- **Pendiente:** ninguno.

### 7) `Assets/_Projet/Scripts/Discovery/SecretRecipeClueSO.cs`
- **Qué cambió (FIX_RECETAS2, R9):** hace alcanzables las pistas cuando la ciudad está bloqueada, manteniendo nivel mínimo.
  - `SecretRecipeClueSO.cs:4` agrega `using VillaDelChef.Core;`.
  - `SecretRecipeClueSO.cs:47-54` obtiene `cityAccessible = CityAccessConfig.IsCityAccessAllowed(out _)` y lo pasa al gate.
  - `SecretRecipeClueSO.cs:60-93` agrega overload `CanCollect(..., bool cityAccessible, out reason)`; el overload anterior delega con `cityAccessible: true`.
  - Regla nueva: `SecretRecipeClueSO.cs:79-80` si nivel insuficiente falla; si `!cityAccessible` retorna `true` (omite quest/amistad/horario).
- **Estado:** completo a nivel código para la estrategia elegida ("no exigir gates de Vicuña mientras la ciudad esté bloqueada").
- **Errores/bugs encontrados:** no encontré error de compilación. La semántica coincide con el prompt R9.
  - **Nota de diseño:** con ciudad bloqueada se omiten misión/amistad/horario, pero se mantiene nivel mínimo. Esto es coherente con la restricción escrita en código/comentario.
- **Pendiente:** validar en runtime/datos que las pistas físicas/alternativas realmente estén disponibles en restaurante cuando ciudad bloqueada (DeepSeek no cambió assets/escena; el gate sí quedó permisivo).

### 8) `Assets/_Projet/Scripts/Discovery/RecipeExperimentUI.cs`
- **Qué cambió:** ningún cambio de DeepSeek detectado en los logs revisados; el archivo aparece consistente.
- **Estado:** completo (sin cambios solicitados por FIX_RECETAS2/SERVICIO_E2E).
- **Errores/bugs encontrados:** no se observaron errores de compilación obvios en revisión estática.
  - Observación menor preexistente/no atribuible a DeepSeek: usa `FindAnyObjectByType`/patrones de UI normales del proyecto; sin señales de media edición.
- **Pendiente:** nada para esta revisión.

### 9) `Assets/_Projet/Scripts/Cooking/ProductionContracts.cs`
- **Qué cambió (FIX_RECETAS2, R10):** añadió clasificación de estaciones que son electrodomésticos de craft.
  - `ProductionContracts.cs:14-39` agrega `IsCraftApplianceStation(StationType)` y `TryGetCraftApplianceType(StationType, out CraftingStationType)`.
- **Estado:** parcial (helper agregado; no resuelve por sí solo el ruteo/cocción si falta infraestructura).
- **Errores/bugs encontrados:**
  - **[Medio / R10 incompleto]** No hay evidencia de "redirección" de recetas de menú inicial que dependan de una estación inexistente a una estación equivalente existente. DeepSeek agregó helpers y (según log) ajustó textos UI en `PhoneUIController.*`, pero no cambió la lógica de selección/cocción para que esas recetas sean preparables sin el mueble/electrodoméstico correcto.
    - Evidencia de cambio limitado: solo `ProductionContracts.cs:14-39` en los archivos revisados de esta lista; `RecipeManager.cs:319-346` ya tiene ruta por `ApplianceWorkstation + CraftingRecipeSO`, pero depende de que exista receta de craft válida y appliance activo.
    - Impacto: si alguna receta inicial exige estación no creada por muebles disponibles al inicio, seguirá bloqueada (el prompt pedía listar y redirigir si afectaba menú inicial).
    - **Corrección exacta propuesta (si se confirma receta inicial afectada):** en la lógica de resolución de estación/cocción (p. ej. donde se valida `requiredStation` para cocinar/ordenar), mapear explícitamente la estación inexistente a la equivalente existente. Ejemplo de patrón (solo si aplica al caso real):
      ```csharp
      public static StationType ResolveCookableStation(StationType required)
      {
          switch (required)
          {
              // ejemplo: caso real confirmado
              // case StationType.HornoLena: return StationType.Horno;
              default: return required;
          }
      }
      ```
      y usar `ResolveCookableStation(...)` en los checks de cocina/orden. **No aplicar sin confirmar el caso real.**
- **Pendiente (R10):** entregar la lista concreta de estaciones declaradas en recetas que ningún mueble crea y confirmar si alguna del menú inicial depende de ellas; si sí, redirigir por código. Esto no quedó documentado en informe.

### 10) `Assets/_Projet/Scripts/Core/Editor/Recetas2EditModeTests.cs`
- **Qué cambió:** archivo de tests nuevo (presente en disco) que cubre R8/QG-13, R5 y R9/R10.
  - Cubre: nivel efectivo save vs progression (`R8_LoadUnlockedRecipes_UsesMaxOfSaveAndProgressionLevel`), reevaluación por maestría al cargar (`QG13_LoadFromSaveData...`, `QG13_OnLoadGame...`), redirección de recompensa oculta (`R5_*`), gate de pistas con ciudad bloqueada (`R9_*`), y clasificación/validez de recetas craft de electrodomésticos (`R10_*`).
- **Estado:** completo como borrador de cobertura; no ejecutado por mí (prohibido ejecutar Unity).
- **Errores/bugs encontrados (estáticos):**
  - **[Bajo / cobertura faltante]** No prueba el camino `RecipeManager.IsRecipeOrderable()` donde quedó la lógica vieja de nivel (`RecipeManager.cs:336`), por lo que no detectaría la inconsistencia R8 señalada arriba.
    - **Corrección exacta propuesta:** agregar un test EditMode que configure save/progression con niveles divergentes y verifique `IsRecipeOrderable` para una receta de craft/appliance dependiente de nivel (con mocks mínimos de `CraftingManager`/appliance activos según patrón existente en tests).
  - **[Bajo / supuesto de entorno]** `R10_CraftApplianceRecipes_HaveValidCraftRecipeForPreparedDish` depende de assets `Resources/Recipes/rec_*` y `Resources/CraftingRecipes/*`. Es válido para este proyecto, pero fallará si esos assets se mueven/renombran.
- **Pendiente:** ejecutar la suite en Unity Editor/CI (el director) para confirmar compilación + PASS.

## Cambios de DeepSeek fuera de la lista (solo nota de riesgo de compilación)

Detectados por el log FIX_RECETAS2 (no revisados línea por línea aquí por no estar en la lista solicitada, pero son relevantes a compilación):
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` (agrega `using VillaDelChef.Cooking;` y usa `ProductionProfiles.IsCraftApplianceStation`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (agrega `using VillaDelChef.Cooking;` y usa `ProductionProfiles.IsCraftApplianceStation`).

Ambos símbolos existen en `VillaDelChef.Cooking.ProductionProfiles`, por lo que la referencia parece válida.

## Qué quedó pendiente por tarea

### SERVICIO_E2E_DS (incompleta)
- Falta crear runner PlayMode E2E (patrón `FirstSessionSoloRestaurantePlayModeRunner`) y su salida en `Reports/L4_12/LANZ/servicio_e2e_playmode.txt`.
- Falta cubrir escenarios 1-7 del prompt (cliente completo/pago/mesa sucia, bloqueo limpieza jugador/ayudante, grupos 2-4, paciencia, guardar/cargar a mitad de servicio, 3 mesas simultáneas, construcción durante servicio).
- Falta corregir bugs de servicio encontrados con evidencia archivo:línea y pruebas EditMode adicionales.
- Falta informe `Reports/L4_12/AGY/SERVICIO_E2E.md`.
- Falta aplicar la nota del director sobre timeout en `Inicializacion` (informar exactamente qué singleton falta antes del timeout y arreglar bug real si corresponde).

### FIX_RECETAS2 (parcialmente aplicada)
- R8/QG-13: aplicado en RecipeManager/RecipeMasteryManager + test; falta homogeneizar `IsRecipeOrderable` al mismo cálculo de nivel efectivo.
- R5: aplicado para `rec_mote_con_huesillos`; falta endurecer fallback para no devolver hidden si no hay equivalente visible.
- R9: aplicado en gate por código; falta validación runtime/escena de que la pista sea físicamente obtenible en restaurante en modo ciudad bloqueada.
- R10: helper/UI parcial; falta la lista explícita de estaciones sin mueble y la redirección por código si alguna receta inicial está afectada.
- Falta informe `Reports/L4_12/AGY/FIX_RECETAS2.md`.

## No acciones realizadas (cumplimiento)

- No edité ningún archivo del proyecto (solo creé este reporte solicitado).
- No ejecuté git, no borré archivos, no instalé paquetes, no ejecuté Unity.
