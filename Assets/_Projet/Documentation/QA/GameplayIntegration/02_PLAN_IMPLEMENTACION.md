# Plan de Implementación Técnica — Villa del Chef 1.0

**Fecha**: 25 de Octubre de 2026  
**Foco**: Integración de Sistemas de Jugabilidad y Certificación de Calidad  

---

## 1. Enfoque de Diseño y Directivas Arquitectónicas

Para garantizar el cumplimiento estricto de las directivas del proyecto (AGENTS.md, Canon de Cocina R15, Canon de Tiendas y Móvil R13-R14, Gravitas Rule 1-6):

1. **Inviolabilidad de Archivos de Escena**: No alterar `02_Restaurant.unity` directamente; utilizar inicializadores en runtime (`RuntimeInitializeOnLoadMethod`) para inyectar objetos físicos y suscripciones.
2. **Inviolabilidad de Serialización**: Preservar intactos los nombres y firmas de campos en `SaveData.cs` (`unlockedRecipes`, `tutorialStep`, `level`, `coins`, `experience`).
3. **Idempotencia y Robustez Transaccional**:
   - Cada operación destructiva (consumo de ingredientes o gasto de monedas) debe contar con validación previa de stock y capacidad de entrega garantizada.
   - Si la entrega falla, se ejecuta compensación (rollback) inmediata.

---

## 2. Desglose Técnico por Fases

### Fase 1: Maestría Culinaria (`RecipeMasteryUI.cs`)
- Implementar el predicado `IsServableDish(RecipeSO recipe)`:
  - Excluir recetas con `recipe.sellPrice <= 0`.
  - Excluir recetas que generen insumos intermedios (`recipe.outputIngredient != null`).
- Integrar 5 estados canónicos en las tarjetas de maestría:
  1. *Bloqueada*: Receta aún no descubierta ni aprendida.
  2. *Descubierta / Aprendiz (0★)*: Lista para cocinar, contador de servicios 0/3.
  3. *En Progreso (1★ a 4★)*: Barra de progreso normalizada hacia la siguiente estrella.
  4. *Maestría Máxima (5★)*: Insignia dorada permanente con la corona de chef maestro.
  5. *Bonificación Activa*: Etiqueta informativa con el multiplicador correspondiente (+5% oro/xp, -5% tiempo, porción extra, +10% propina).

### Fase 2: Experimentación Física en Cocina (`RecipeExperimentService.cs`, `RecipeExperimentUI.cs`)
- Ampliar `IsTechniqueAllowedForStation` para dar cobertura completa a:
  - `CookingStation`: Cocina (`Cocido`, `Hervido`), Horno (`Horneado`), Parrilla (`Asado`), Freidora (`Frito`).
  - `ApplianceWorkstation`: Congelador (`Congelado`, `Descongelado`), Microondas (`Recalentado`), Lavavajillas/Fregadero (`Lavado`), Molino (`Molienda`).
  - `CraftingStation`: Mesa de Amasado (`Amasado`), Procesador de Alimentos (`Picado`), Marmita Dulce (`Mezcla/Confitura`), Tostadora (`Tostado`).
- Introducir mutex booleano `processing` en `RecipeExperimentService` para prevenir pérdidas por clics múltiples.
- Enviar retroalimentación visual clara sin consumir ingredientes si la estación es incompatible.

### Fase 3: Descubrimiento de Recetas en Vicuña (`RecipeDiscoveryWorldBootstrap.cs`)
- Diseñar `RecipeDiscoveryWorldBootstrap` con ejecución `AfterSceneLoad`:
  - Escondite 1: Caja de recetas en el restaurante `(6.0, 2.5, 0.0)`.
  - Escondite 2: Atril de madera en la plaza del mercado `(22.0, 5.0, 0.0)`.
  - Escondite 3: Tarro de notas cerca del puesto de Elena `(25.5, 8.5, 0.0)`.
- Configurar colisionadores `BoxCollider2D` con `isTrigger = true` para no bloquear el paso del jugador ni de los NPC.
- Vincular con `SecretRecipeCache` e interactuador `IInteractable`.

### Fase 4: Blindaje del Modo Construcción (`PhoneUIController.cs`)
- Crear detector `HandleBuildModeToggled(bool isBuildMode)`:
  - Al entrar en modo construcción: llamar `ForceClosePhone()`, apagar `phoneTab.gameObject.SetActive(false)`, y poner `CanvasGroup.blocksRaycasts = false`.
  - Desactivar escucha de la tecla `KeyCode.P`.
  - Rechazar invocaciones manuales a `TogglePhone()` y `OpenToView()`.
  - Al salir de modo construcción: restaurar la pestaña en su posición canónica no intrusiva.

### Fase 5: Progresión y Niveles de Chef (`ProgressionManager.cs`, `LevelUpModalUI.cs`)
- Verificar que `AddExperience` calcule correctamente el nivel con la fórmula `50 + (level - 1) * 75`.
- Disparar `GameEvents.TriggerLevelUp(currentLevel)` y enlazarlo con `LevelUpModalUI` para presentar la recompensa visual.
- Sincronizar de forma inmediata con `SaveData.level` y `SaveData.experience`.

### Fase 6: Chef Matías — Catálogo Semanal Rotativo
- Crear `ChefMatiasVendorController` heredando de `VendorController`:
  - Rotación determinista cada 7 días: `weekIndex = ((currentDay - 1) / 7) % 4`.
  - 4 catálogos temáticos: Masas y tradición, Guisos campesinos, Parrillas del secano, Dulces elquinos.
- Blindar `VendorController.IsCatalogEntryPurchasable`:
  - Comprobar si `RecipeManager.IsRecipeUnlocked(recipeID)` es verdadero; rechazar compra si ya está aprendida.
  - Soportar tarjeta visual en `VendorUI` con indicador `✓ Aprendida` y botón deshabilitado.
- Crear `ChefMatiasWorldBootstrap` para ubicar el puesto de madera en la plaza del mercado (`X = 28, Y = 7`).

### Fase 7: Tutorial Contextual Desacoplado (`ContextualTutorialManager.cs`)
- Desarrollar guía contextual mediante avisos no intrusivos en pantalla.
- Utilizar llaves `PlayerPrefs` independientes (`vdc_tut_experiment`, `vdc_tut_mastery`, `vdc_tut_secret`, `vdc_tut_matias`).
- Respetar al 100% el progreso del tutorial lineal existente (`TutorialStep` 0 a 5).

### Fase 8: QA y Certificación Automatizada (`GameplayMasterQA25Tests.cs`)
- Redactar batería exhaustiva de 25 pruebas unitarias y de integración que validen todos los contratos de jugabilidad de forma automatizada en Unity Batchmode.
