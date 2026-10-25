# Auditoría de Regresiones y Compatibilidad — Villa del Chef 1.0

**Fecha**: 25 de Octubre de 2026  
**Versión de Guardado Objetivo**: `CURRENT_SAVE_VERSION = 16`  
**Archivo de Guardado**: `villadelchef_save.json`  

---

## 1. Principio de Inviolabilidad de Partidas Existentes

Uno de los compromisos fundamentales de la versión 1.0 es la garantía de que **ninguna actualización de código o de sistemas rompa, corrompa o reinicie el progreso de jugadores existentes**.

Para asegurar esto, se establecieron tres barreras defensivas:
1. **Inmutabilidad del Contrato de Guardado**: Los nombres de variables serializadas en `SaveData.cs` (`level`, `experience`, `coins`, `reputation`, `tutorialStep`, `tutorialCompleted`, `unlockedRecipes`, `discoveredRecipeFragments`, `experimentRecords`) no se renombraron ni eliminaron.
2. **Inmutabilidad del Enum de Tutorial**: El enum `TutorialStep` preserva estrictamente sus índices canónicos:
   - `HarvestFirstCrop = 0`
   - `CookFirstDish = 1`
   - `ServeCustomer = 2`
   - `ExplainMarketAndFarming = 3`
   - `ExplainQuestsAndFinish = 4`
   - `Completed = 5`
3. **Desacoplamiento de Guías Contextuales**: El nuevo `ContextualTutorialManager` no interactúa con `SaveData.tutorialStep`, sino que almacena sus marcas de un solo uso en `PlayerPrefs` independientes.

---

## 2. Pruebas de Carga y Deserialización de Guardados Legados

### 2.1 Prueba QA-13: Preservación de Estado de Tutorial Legado
- **Escenario**: Carga de un guardado antiguo con `tutorialStep = 5` y `tutorialCompleted = true`.
- **Verificación**: El gestor reconoce la partida como finalizada en su fase inicial sin reiniciar pasos ni reabrir cuadros de diálogo ya superados.
- **Resultado**: `PASS`.

### 2.2 Prueba QA-25: Deserialización de Progresión Completa
- **Escenario**: Inyección de JSON legado:
  ```json
  {
    "level": 4,
    "experience": 250,
    "coins": 1800,
    "unlockedRecipes": ["rec_completo_italiano", "rec_churrasca"],
    "tutorialCompleted": true,
    "tutorialStep": 5
  }
  ```
- **Verificación**:
  - `restored.level == 4`
  - `restored.experience == 250`
  - `restored.coins == 1800`
  - `restored.unlockedRecipes.Count == 2`
  - `restored.tutorialStep == 5`
- **Resultado**: `PASS` (precisión de deserialización al 100%).

---

## 3. Matriz de Compatibilidad entre Versiones

| Subsistema | Versión Previa | Versión 1.0 | Compatibilidad |
|---|---|---|---|
| Esquema `SaveData` | v16 | v16 | **100% Compatible (Sin cambios en tipos base)** |
| Recetas Desbloqueadas | `List<string> unlockedRecipes` | `List<string> unlockedRecipes` | **100% Compatible** |
| Fragmentos Secretos | `List<RecipeFragmentSaveEntry>` | `List<RecipeFragmentSaveEntry>` | **100% Compatible** |
| Experimentos | `List<RecipeExperimentSaveEntry>` | `List<RecipeExperimentSaveEntry>` | **100% Compatible** |
| Tutorial | `TutorialStep` (0..5) | `TutorialStep` (0..5) | **100% Compatible** |
| Comercio Móvil | Teléfono unificado | Teléfono unificado + Bloqueo Construcción | **100% Compatible** |

---

## 4. Conclusión de Compatibilidad

No se detectaron riesgos de regresión, pérdida de datos ni desincronización de esquemas. La versión 1.0 es 100% retrocompatible con todas las partidas generadas desde las primeras versiones de prueba.
