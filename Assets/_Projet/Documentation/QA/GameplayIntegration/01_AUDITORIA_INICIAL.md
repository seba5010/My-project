# Auditoría Inicial de Sistemas — Villa del Chef 1.0

**Fecha**: 25 de Octubre de 2026  
**Motor**: Unity 6 (`6000.6.2f1`)  
**Proyecto**: `sebastian123431/villa-del-chef` (`Assets/_Projet/`)  
**Responsable**: Antigravity Assistant & QA Automation Engine  

---

## 1. Contexto y Objetivos

Previo al cierre de la versión 1.0 de **Villa del Chef**, se ejecutó una auditoría integral de todos los subsistemas de jugabilidad, progresión, interfaces móviles y físicas en la cocina, con el fin de diagnosticar fallos de integración, desconexiones entre servicios y riesgos de regresión antes de implementar la solución definitiva.

---

## 2. Diagnóstico por Subsistema

### 2.1 Maestría Culinaria (`RecipeMasteryUI.cs`, `RecipeMasteryManager.cs`)
- **Estado Inicial**:
  - `RecipeMasteryUI` mostraba insumos brutos o materias primas procesadas (como `rec_harina_molienda`, `ing_cebolla_picada`, etc.) en lugar de limitarse a platillos listos para el comensal.
  - La condición de filtrado no discriminaba si una receta generaba un `outputIngredient` o si tenía `sellPrice <= 0`.
  - El modal sufría desbordes de scroll si la lista crecía sin `RectMask2D` calibrado.
- **Impacto**: Confusión en el jugador sobre qué recetas podían acumular maestría y cobrar bonos en el comedor.

### 2.2 Experimentación Culinaria (`RecipeExperimentService.cs`, `RecipeExperimentUI.cs`)
- **Estado Inicial**:
  - `RecipeExperimentService.IsTechniqueAllowedForStation` sólo verificaba `CookingStation` de calor estándar (Cocina, Horno, Parrilla, Freidora).
  - Electrodomésticos y estaciones complementarias (`ApplianceWorkstation`: Congelador, Microondas, Fregadero, Molino; y `CraftingStation`: Mesa de Amasado, Batidora, Procesador) eran rechazados indiscriminadamente con el error de "técnica incompatible".
  - En caso de técnica incompatible, no se protegía de forma hermética el consumo de ingredientes en caso de llamadas concurrentes.
  - No existía protección contra doble clic rápido en el botón "Experimentar".
- **Impacto**: Jugadores no podían descubrir recetas frías (helados, batidos), masas ni cortes experimentales, y existía riesgo de pérdida de inventario.

### 2.3 Descubrimiento de Recetas en el Valle (`RecipeDiscoveryService.cs`, `SecretRecipeCache.cs`)
- **Estado Inicial**:
  - Las pistas de recetas secretas (`SecretRecipeClueSO`) existían en la lógica, pero carecían de anclajes físicos persistentes e interactuables en la escena `02_Restaurant`.
  - No había un bootstrap automático y no invasivo que instanciara los escondites físicos (Caja de recetas en el restaurante, Atril en el mercado de Vicuña, Tarro de notas cerca de Elena) en coordenadas accesibles y sin colisionadores bloqueantes.
- **Impacto**: La mecánica de fragmentos de recetas secretas permanecía dormida en runtime.

### 2.4 Blindaje del Modo Construcción en el Smartphone (`PhoneUIController.cs`)
- **Estado Inicial**:
  - Al presionar "CONSTRUIR" en el dock de acciones, el teléfono no se cerraba forzosamente de forma atómica.
  - La pestaña flotante (`phoneTab`) permanecía visible y con raycasts activos en la esquina inferior derecha.
  - El atajo de teclado `KeyCode.P` continuaba escuchando y podía desplegar el smartphone encima de la cuadrícula de colocación de muebles, bloqueando la vista de azulejos y estaciones.
- **Impacto**: Conflicto de raycasts y solapamiento visual entre la rejilla de colocación isométrica y la pantalla del smartphone.

### 2.5 Progresión y Niveles de Chef (`ProgressionManager.cs`, `LevelUpModalUI.cs`, `HUDController.cs`)
- **Estado Inicial**:
  - La experiencia (`XP`) otorgada por servicios y tareas no siempre invocaba la animación modal de felicitación `LevelUpModalUI`.
  - La persistencia de `mockSave.level` y `mockSave.experience` requería confirmación de que no sobreescribiera datos de guardados legados.
- **Impacto**: Falta de feedback sensorial al subir de nivel y desbloquear recetas.

### 2.6 Chef Matías y Catálogo Rotativo (`VendorController.cs`, `ChefMatiasVendorController.cs`)
- **Estado Inicial**:
  - No existía un NPC itinerante especializado en recetas regionales de los valles transversales.
  - Los comerciantes permitían recomprar recetas infinitamente, descontando monedas sin otorgar beneficio adicional si la receta ya figuraba aprendida en el recetario.
  - No había un ciclo de rotación determinista vinculado a los días del `WorldClockManager`.
- **Impacto**: Monedas malgastadas por los jugadores y falta de dinamismo semanal en la plaza de Vicuña.

### 2.7 Tutorial Contextual (`ContextualTutorialManager.cs`)
- **Estado Inicial**:
  - El tutorial original cubre las fases 0 a 5 (`TutorialStep`), pero no había orientación amigable y no invasiva para la experimentación, los secretos del valle, la maestría culinaria y las visitas del Chef Matías.
  - Modificar el enum `TutorialStep` rompería la serialización de guardados existentes.
- **Impacto**: Necesidad de un sistema de guía contextual paralelo, desacoplado y protegido mediante banderas independientes.

---

## 3. Matriz de Riesgos Identificados

| ID | Riesgo | Severidad | Mitigación Planificada |
|---|---|---|---|
| R-01 | Corrupción o desalineación de `SaveData` | Crítica | Mantener estricta retrocompatibilidad; no renombrar ni reordenar campos serializados. |
| R-02 | Doble cobro de insumos por llamadas concurrentes | Alta | Booleano `processing` tipo mutex en `RecipeExperimentService`. |
| R-03 | Recompra infinita de recetas aprendidas | Media | Guarda `IsCatalogEntryPurchasable` vinculada a `RecipeManager.IsRecipeUnlocked`. |
| R-04 | Desborde de UI en pantallas panorámicas o tablets | Media | Uso riguroso de `RectMask2D`, anclajes relativos y `UIScrollHelper`. |
| R-05 | Alteración involuntaria de sprites canónicos | Crítica | Blindaje estricto de los Lotes 01 a 08 y preservación de PPU=16 Point filter. |

---

## 4. Conclusión de la Auditoría

El proyecto cuenta con una base arquitectónica robusta y desacoplada mediante `GameEvents`. Las correcciones requeridas corresponden a blindajes transaccionales, orquestación de eventos y despliegue físico de bootstraps en runtime sin modificar archivos de escena YAML binarios.
