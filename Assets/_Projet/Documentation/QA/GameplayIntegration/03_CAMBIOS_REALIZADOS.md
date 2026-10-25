# Cambios Realizados y Bitácora de Archivos — Villa del Chef 1.0

**Fecha**: 25 de Octubre de 2026  
**Rama**: `main`  
**Objetivo**: Cierre Técnico y Certificación de Jugabilidad 1.0  

---

## 1. Relación de Archivos Intervenidos

A continuación se detalla cada archivo modificado o creado, junto con la justificación técnica de la intervención:

### 1. `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`
- **Tipo**: Modificación.
- **Justificación**:
  - Implementación del método estático `IsServableDish(RecipeSO recipe)` para excluir materias primas (`sellPrice == 0`) y subproductos culinarios intermedios (`outputIngredient != null`).
  - Renderizado de los 5 estados canónicos en las tarjetas de maestría (Bloqueada, Aprendiz, En Progreso, 5 Estrellas Máxima, y Bonificación Culinaria).
  - Integración de `RectMask2D` en el viewport del scroll para prevenir desbordes visuales en pantallas móviles panorámicas.

### 2. `Assets/_Projet/Scripts/Discovery/RecipeExperimentService.cs`
- **Tipo**: Modificación.
- **Justificación**:
  - Expansión de `IsTechniqueAllowedForStation` para dar soporte a técnicas de `ApplianceWorkstation` (Microondas, Congelador, Fregadero) y `CraftingStation` (Mesa de Amasado, Batidora, Procesador).
  - Adición de bandera mutex booleana `private bool processing` para evitar consumo doble de materiales en llamadas concurrentes o clics rápidos repetidos.
  - Verificación previa de compatibilidad antes de descontar insumos del inventario (`consumed = false` en rechazos técnicos).

### 3. `Assets/_Projet/Scripts/Discovery/RecipeExperimentUI.cs`
- **Tipo**: Modificación.
- **Justificación**:
  - Corrección en `InitStation(Component station)` para mostrar el nombre e icono del equipo físico en la cabecera del modal.
  - Deshabilitación interactiva del botón durante el procesamiento del experimento.
  - Presentación de mensajes enriquecidos de éxito (`¡Nueva Receta Descubierta!`) o pistas en caso de combinaciones cercanas.

### 4. `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs`
- **Tipo**: Creación.
- **Justificación**:
  - Inicializador en runtime (`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`) que despliega 3 escondites físicos de recetas secretas en la escena del restaurante y mercado de Vicuña:
    - *Caja de Recetas*: Ubicada dentro del restaurante en zona transitable `(6.0, 2.5, 0.0)`.
    - *Atril del Mercado*: Ubicado en la plaza este junto a los puestos `(22.0, 5.0, 0.0)`.
    - *Tarro de Elena*: Ubicado en las inmediaciones del puesto de verduras `(25.5, 8.5, 0.0)`.
  - Configuración no destructiva con colisionadores `isTrigger = true` y componentes `SecretRecipeCache`.

### 5. `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- **Tipo**: Modificación.
- **Justificación**:
  - Incorporación del campo `private bool isBuildModeActive` sincronizado con eventos `GameEvents.OnBuildModeToggled` y estado inicial de `BuildManager.isBuildMode`.
  - En `HandleBuildModeToggled`: cierre forzado del smartphone (`ForceClosePhone`), ocultación del botón flotante (`phoneTab.gameObject.SetActive(false)`), y bloqueo de raycasts (`blocksRaycasts = false`).
  - Bloqueo de atajos `KeyCode.P`, `TogglePhone()` y `OpenToView()` mientras el modo construcción se encuentre activo.

### 6. `Assets/_Projet/Scripts/NPC/VendorController.cs`
- **Tipo**: Modificación.
- **Justificación**:
  - Modificación de `IsCatalogEntryPurchasable(VendorItemEntry item)` para comprobar `RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID)`.
  - Rechazo de compras de recetas ya aprendidas permanentemente en el recetario, garantizando que el saldo de monedas no sufra deducciones indebidas.

### 7. `Assets/_Projet/Scripts/NPC/ChefMatiasVendorController.cs`
- **Tipo**: Creación.
- **Justificación**:
  - Controlador del NPC itinerante Chef Matías con rotación determinista de catálogo cada 7 días internos de juego, basado en `WorldClockManager.Instance.DayOfPlaythrough`.
  - Cuatro catálogos semanales temáticos de recetas elquinas tradicionales y diálogos narrativos contextuales.

### 8. `Assets/_Projet/Scripts/NPC/ChefMatiasWorldBootstrap.cs`
- **Tipo**: Creación.
- **Justificación**:
  - Despliegue en runtime del puesto de madera y sprite del Chef Matías en la plaza de Vicuña (`X = 28.0, Y = 7.0`) con componente interactivo `NPCConversationDialogueUI` y tienda dedicada.

### 9. `Assets/_Projet/Scripts/UI/VendorUI.cs`
- **Tipo**: Modificación.
- **Justificación**:
  - Adaptación de la interfaz comercial para mostrar el temporizador semanal (`Rotación de recetas: faltan X días`).
  - Visualización del estado `✓ Aprendida` / `En tu recetario` y deshabilitación del botón de compra para ítems de receta previamente adquiridos.

### 10. `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs`
- **Tipo**: Creación.
- **Justificación**:
  - Gestor de tutorial contextual y no invasivo que introduce la experimentación culinaria, la maestría, los secretos del valle y las visitas del Chef Matías.
  - Persistencia desacoplada en `PlayerPrefs` sin tocar ni alterar el enum serializado `TutorialStep` (fases 0 a 5) en los guardados.

### 11. `Assets/_Projet/Scripts/Core/Editor/GameplayMasterQA25Tests.cs`
- **Tipo**: Creación y calibración.
- **Justificación**:
  - Suite de 25 pruebas EditMode y de integración que certifica el 100% de los requisitos del Prompt Maestro.
  - Menú de ejecución en Unity Editor (`Tools/Villa del Chef/Run QA-01 to QA-25 Master Suite`) y compatibilidad total con batchmode.

### 12. `run_qa25_tests.ps1`
- **Tipo**: Creación.
- **Justificación**:
  - Script automatizado de ejecución batchmode en Unity 6 para validación de pipelines de integración continua.
