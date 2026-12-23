# LOTEA_RESTOS — UAT-007 y UAT-018 cerrables con código

**Agente:** Subq Savant (SubQ Savant 1.4 Free) · **Tarjeta marco:** `VDC-L4-08` (Lote A de la Auditoría v2) · **Fecha:** 2026-12-17
**Fuente de la tarea:** `Reports/L4_12/L4_08/RESUMEN_L4_08.md` (UAT-007 y UAT-018 en `REQUIERE_PLAYMODE`) y auditoría v2 citada en `Reports/L1_04/nv_WORD_CAP64.md` / `Assets/_Projet/Documentation/PlanLanzamiento/TRAZABILIDAD_WORD_V1.md:230,241,307,308`.
**Estado de pruebas:** Unity EditMode `NOT_RUN` en esta sesión (sin Unity ni terminal). Solo revisión estática.

---

## UAT-007 — Menú principal: selector de ventana y guardado al cerrar Opciones

### Problema auditado
`UI/MainMenuController.cs` carecía de selector de ventana/pantalla completa y cerraba el panel de Opciones sin guardar explícitamente (la auditoría v2 cita las líneas 109-157 y 487-491; hoy el panel se cierra en `OnCloseOptionsClicked`). `PauseMenuUI` ya lo resuelve en la escena de gameplay: `SaveAndReturnToMenu` (`PauseMenuUI.cs:681-687`) y `QuitGame` (`:704-713`) llaman a `SaveManager.Instance.SaveGame()` y `ToggleFullscreen` (`:689-702`) alterna `Screen.fullScreenMode`.

### Cambios (archivo:línea actual)
- `Assets/_Projet/Scripts/UI/MainMenuController.cs:34-35`: campo serializado `fullscreenToggleButton` (opcional; si la escena no lo trae, se crea en runtime).
- `MainMenuController.cs:162`: `ConfigureFullscreenSelector()` al final de `Start`.
- `MainMenuController.cs:169-172`: `NextFullscreenMode(FullScreenMode)` puro y testeable (mismo criterio que `PauseMenuUI.ToggleFullscreen`).
- `MainMenuController.cs:178-185`: `ConfigureFullscreenSelector` cablea el botón una sola vez (quita y vuelve a añadir el listener).
- `MainMenuController.cs:187-220`: `EnsureFullscreenSelector` crea el botón dentro de `optionsPanel` (anclado abajo del selector de FPS y arriba de VOLVER) solo si falta; es idempotente.
- `MainMenuController.cs:222-228`: `ToggleFullscreenMode` alterna ventana/pantalla completa y restablece 1280x720 al pasar a ventana.
- `MainMenuController.cs:230-240`: etiqueta dinámica "Modo ventana" / "Pantalla completa".
- `MainMenuController.cs:569-574`: `OnCloseOptionsClicked` ahora llama a `PersistMenuSettings()` antes de ocultar el panel.
- `MainMenuController.cs:576-583`: `PersistMenuSettings` usa **la única vía existente**, `SaveManager.Instance.SaveGame()` (la misma que `PauseMenuUI`), sin duplicar lógica de guardado.
- `MainMenuController.cs:585-592`: `OnCreditsClicked` guarda también si las Opciones estaban abiertas y se cambia a Créditos por esa misma vía.

No se tocó `AmbientCharacter*` ni el fondo del menú.

### Supuestos
- "Selector" que pide la auditoría = control de ventana/pantalla completa (la auditoría v2 dice literalmente que el panel "no permite cambiar a modo ventana").
- Escenas prohibidas en esta tarea: el selector se construye en runtime si la escena no lo trae; no se editó `01_MainMenu.unity`.
- Si no hay partida cargada (`CurrentSave == null`), `SaveGame()` no hace nada y no lanza excepción (comportamiento existente del `SaveManager`).

---

## UAT-018 — Paciencia inicial con el tiempo real de preparación

### Problema auditado
`Customers/CustomerController.cs:67-77,1390-1394` calculaba el piso de paciencia solo con `orderedDish.cookTimeSeconds + serviceBufferSeconds`, sin sumar descongelado, lavado, elaboraciones de electrodoméstico ni cocciones intermedias.

### Pipeline y fuentes de datos encontradas
- `RecipeSO.cookTimeSeconds`, `requiredIngredients`, `outputIngredient` (`ScriptableObjects/RecipeSO.cs`).
- `IngredientSO.preservationState`, `washedVariant`, `thawedVariant`, `frozenVariant`, `previousStage` (`ScriptableObjects/IngredientSO.cs`).
- `CraftingRecipeSO.craftTimeSeconds`, `requiredIngredients`, `resultIngredient`, `resultDish`, `outputKind` (`ScriptableObjects/CraftingRecipeSO.cs`).
- Duraciones de conversión del pipeline: lavado 3 s y descongelado 8 s (`ApplianceWorkstation.cs:102-104`; antes literales en `WorkerProductionPlanner.cs`, ahora constantes compartidas).
- `StationSO` se revisó y no contiene tiempos (solo sprites, sockets y superficie): no hay dato temporal que sumar desde la estación.

### Cambios (archivo:línea actual)
- `Assets/_Projet/Scripts/Cooking/RecipePreparationTime.cs` (NUEVO):
  - `ComputeSeconds(RecipeSO)` usa los catálogos de `Resources/Recipes` y `Resources/CraftingRecipes` con caché de runtime.
  - `ComputeSeconds(RecipeSO, IList<RecipeSO>, IList<CraftingRecipeSO>)` es el cálculo puro: cocción final (o elaboración del plato si es `PreparedDish`) + por cada insumo distinto: descongelado si está congelado, lavado si tiene variante lavada, tiempo de elaboración en electrodoméstico y tiempo de cocción intermedia, recursivo con `MaxChainDepth = 4` y deduplicación por `ingredientID` para cortar ciclos.
- `CustomerController.cs:67-77`: documentación y nombre del parámetro (`preparationTimeSeconds`); la fórmula `max(base, preparación + margen)` no cambia, por lo que `UatP0RegressionTests.CustomerPatience_AlwaysCoversCookTimePlusServiceBuffer` sigue válido.
- `CustomerController.cs:1390-1394`: una sola línea de cálculo pasa a `RecipePreparationTime.ComputeSeconds(orderedDish)`.
- `Assets/_Projet/Scripts/Workers/WorkerProductionPlanner.cs:162,171`: usan `RecipePreparationTime.WashSeconds` / `DefrostSeconds` para no duplicar las duraciones canónicas.

### Supuestos
- Cada etapa distinta se cuenta una vez por plato (preparación por lotes): es una estimación del orden de preparación sin ayudante, no una simulación de stock real.
- Descongelado conservador de 8 s (congelador); el microondas tarda 1,4 s. Lavado solo si el insumo no está ya lavado.
- El margen de servicio de 18 s (`serviceBufferSeconds`) sigue cubriendo trayectos y entrega; no se modificó.
- El piso de paciencia crece: es el objetivo de UAT-018 (hoy era insuficiente), pero el balance fino corresponde a la prueba humana.

---

## Pruebas EditMode

Archivo: `Assets/_Projet/Scripts/Core/Editor/LoteARestosEditModeTests.cs` (NUEVO, 5 casos).

| Prueba | Qué fija |
|---|---|
| `UAT007_FullscreenSelector_TogglesBetweenWindowedAndFullscreen` | `NextFullscreenMode` alterna ventana ↔ pantalla completa y vuelve a ventana desde maximizada. |
| `UAT007_OptionsPanel_GetsFullscreenSelector_WhenSceneHasNone` | Sin botón serializado, `ConfigureFullscreenSelector` crea un único selector con etiqueta válida bajo `optionsPanel`; segunda llamada no duplica. |
| `UAT007_ClosingOptions_PersistsMenuSettings` | `OnCloseOptionsClicked` oculta el panel y escribe música, SFX y FPS con `SaveManager.SaveGame()` en un archivo temporal aislado (sin tocar el save real). |
| `UAT018_PreparationTime_SumsCookingAndPreviousStages` | Receta sintética: 12 s de cocción + 8 s descongelado + 3 s lavado + 8 s elaboración + 10 s cocción intermedia = 41 s. |
| `UAT018_InitialRecipes_PatienceCoversPreparationWithoutHelper` | Para todas las recetas `unlockLevel <= 1` reales: preparación ≥ cocción y paciencia (clientes de 30 s y 60 s) > preparación total. |

`NOT_RUN`: no se ejecutó Unity ni la suite en esta sesión (restricción del brief). La compilación y la corrida quedan para la dirección.

---

## Pendientes
- Compilar y correr la suite EditMode en Unity 6000.6.2f1.
- Play Mode en build Windows standalone: ventana nativa, Alt+Enter, retorno al menú y salida (parte de UAT-007 que no es de código).
- Prueba humana de una jornada: cronometrar pedidos iniciales sin ayudante para calibrar el nuevo piso de paciencia (UAT-018).
- Si se quiere que el selector quede serializado en la escena, lo integra quien edite `01_MainMenu.unity` (escena prohibida en esta tarea).

## Archivos tocados
- `Assets/_Projet/Scripts/Cooking/RecipePreparationTime.cs` (NUEVO)
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/UI/MainMenuController.cs`
- `Assets/_Projet/Scripts/Workers/WorkerProductionPlanner.cs` (constantes compartidas)
- `Assets/_Projet/Scripts/Core/Editor/LoteARestosEditModeTests.cs` (NUEVO)
- `Reports/L4_12/AGY/LOTEA_RESTOS.md` (NUEVO, este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada de bitácora)

Sin escenas `.unity`, arte, `.meta`, `SaveData.cs`, borrados ni operaciones de Git.
