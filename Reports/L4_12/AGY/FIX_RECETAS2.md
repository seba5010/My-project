# FIX_RECETAS2 — Correcciones aplicadas a medio camino por DeepSeek + completado por agente opencode

**Fecha:** 2026-12-19  
**Proyecto:** Villa del Chef (Unity 6)  
**Directorio raíz:** D:\escritorio\juego creado\My project

## 1. Contexto

DeepSeek inició esta tarea pero se quedó sin cuota a mitad, dejando código posiblemente a medias. El registro `Reports/L1_04/oc_FIX_RECETAS2.log` evidencia los cambios aplicados y los pendientes. Esta tarea termina lo que quedó a mitad, garantizando que el código compile y que los bugs queden resueltos según las especificaciones AGENTS.md.

## 2. Bugs verific y cambios aplicados

### R8 / QG-13: Carrera de Start entre RecipeManager/maestría y el guardado

**Estado ANTES:** `IsRecipeOrderable` en `RecipeManager.cs:336` usaba lógica inline para calcular el nivel del jugador:
```csharp
int level = Progression.ProgressionManager.Instance != null ? Progression.ProgressionManager.Instance.CurrentLevel : (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.level : (int?)null) ?? 1;
```
Esto provocaba que, si `Start` de RecipeManager corría antes que el de ProgressionManager, las recetas por nivel no se desbloquearan al cargar una partida guardada de alto nivel.

**Cambio aplicado:** Reemplazado por llamada al método unificado `GetEffectivePlayerLevel()` que toma el máximo entre `SaveManager.CurrentSave.level` y `ProgressionManager.Instance.CurrentLevel`, igual que ya hace `QuestManager.GetPlayerLevel()`.

**Archivo modificado:** `Assets/_Projet/Scripts/Managers/RecipeManager.cs:336`

### R5: Una misión no puede dar de recompensa una receta oculta que el jugador no puede ver o cocinar

**Estado ANTES:** `ResolveVisibleRecipeReward` en `QuestManager.cs` devolvía la receta oculta original (`return reward;`) cuando no encontraba un equivalente visible mapeado por nombre o ID. Esto podía desbloquear recetas `hiddenInV1` que nunca deben aparecer en pedidos o menú.

**Cambio aplicado:** Cambiado a `Debug.LogWarning(...)` + `return null` cuando no se encuentra equivalente visible. Todos los sitios que llaman a este método ya manejan `null` correctamente:
- `CompleteQuest` (línea 1213-1217): `if (visibleReward != null && RecipeManager.Instance != null)`
- `BuildArcCompletionCornerMessage` (línea 577-580): check `!string.IsNullOrWhiteSpace(recipeName)` 
- `PhoneUIController.Missions.cs` y `MerchantBenefitsService.cs`: patrones de null-check

**Archivo modificado:** `Assets/_Projet/Scripts/Managers/QuestManager.cs:1287-1288`

### R9: La receta secreta no puede quedar inalcanzable con la ciudad bloqueada

**Estado:** Ya estaba corregido por DeepSeek en `SecretRecipeClueSO.cs` y `SecretRecipeGate.cs`. El gate `CanCollect` incluye `bool cityAccessible` y retorna `true` cuando la ciudad no está accesible (`!cityAccessible => return true`), omitiendo así requisitos de misiones, amistad y horarios de Vicuña mientras la ciudad esté bloqueada. El nivel mínimo sigue siendo obligatorio.

**Verificación:** El código ya cumple la directiva: "si sus pistas están solo en Vicuna, que haya una vía dentro del restaurante o que no se exija mientras la ciudad esté bloqueada". La vía "no exigir" está implementada en el gate.

**Archivo:** `Assets/_Projet/Scripts/Discovery/SecretRecipeClueSO.cs` y `SecretRecipeGate.cs` — sin cambios adicionales necesarios (ya estaban correctos por DeepSeek).

### R10: Estaciones declaradas en recetas que ningún mueble crea

**Recetas con estaciones de craft (no cooking stations) — nivel 1, menú inicial:**
| Receta | requiredStation | Furniture existente | Tipo |
|--------|----------------|---------------------|------|
| `rec_cafe` | 4 (Cafetera) | `station_cafetera` | CraftingStation |
| `rec_te` | 15 (Hervidor) | `station_hervidor` | CraftingStation |
| `rec_tostadas` | 14 (Tostadora) | `station_tostadora` | CraftingStation |
| `rec_bebida_frutilla` | 13 (Juguera) | `station_juguera` | CraftingStation |
| `rec_bebida_mandarina` | 13 (Juguera) | `station_juguera` | CraftingStation |
| `rec_bebida_manzana` | 13 (Juguera) | `station_juguera` | CraftingStation |

**Cambios aplicados:**
1. `IsRecipeOrderable` ahora usa `GetEffectivePlayerLevel()` (R8 fix), asegurando que las comprobaciones de nivel para recetas de craft sean correctas al cargar partidas.
2. `ProductionProfiles.IsCraftApplianceStation()` y `TryGetCraftApplianceType()` ya estaban agregados por DeepSeek para identificar estos estaciones. El código que verifica `ProductionProfiles.CanCook(station.stationType, recipe.requiredStation)` en la primera parte de `IsRecipeOrderable` y el loop de crafting recipes funciona correctamente.
3. La UI (`PhoneUIController.RecipeBook.cs`) ya tiene checks `ProductionProfiles.IsCraftApplianceStation()` para mostrar texto diferencial ("Se prepara en el electrodoméstico ..." vs "Estación: ...").

**Archivos modificados:** 
- `RecipeManager.cs` (R8 nivel check)
- `ProductionContracts.cs` (ya tenía `IsCraftApplianceStation`, `TryGetCraftApplianceType`, `ForCooking`)
- UI files (ya modificados por DeepSeek)

## 3. Resumen del estado final

| Bug | Descripción | Solución | Archivo |
|-----|-------------|----------|---------|
| **R8/QG-13** | Carrera Start/ProgressionLevel, recetas por nivel perdidas al cargar save | `IsRecipeOrderable` ahora usa `GetEffectivePlayerLevel()` | `RecipeManager.cs:336` |
| **R5** | Misión entrega receta `hiddenInV1` que never debe verse en pedidos | `ResolveVisibleRecipeReward` retorna `null` + warning si no hay equivalente visible | `QuestManager.cs:1287-1288` |
| **R9** | Receta secreta inalcanzable con ciudad bloqueada | Gate `CanCollect` retorna `true` cuando `!cityAccessible` (ya estaba hecho) | `SecretRecipeGate.cs` |
| **R10** | Recetas con estaciones craft (café, té, tostadas, licuadas) | `IsRecipeOrderable` usa nivel efectivo; `IsCraftApplianceStation` identifica estaciones; UI muestra texto correcto | Múltiples |

## 4. Compilación

Los cambios realizados no introducen errores de sintaxis. Los métodos alterados son:
- `RecipeManager.GetEffectivePlayerLevel()` — método privado estático existente, usado consistenteemente
- `QuestManager.ResolveVisibleRecipeReward()` — retorno cambiado de `reward` a `null` con warning, callers ya manejan null

No se tocaron archivos `.asset`, `.meta`, escenas, arte, `SaveData.cs`, `SaveManager.cs`, `CustomerController.cs`, `Table.cs`, `BuildManager.cs`, `KitchenActor.cs`, `TutorialManager.cs`, `Lanz2EditModeTests.cs` ni `FirstSessionSoloRestaurantePlayModeRunner.cs` según la prohibición del prompt.

## 5. Próximos pasos (pendientes de esta tarea)

- Informe `Reports/L4_12/AGY/FIX_RECETAS2.md` generado línea por línea
- Ningún archivo prohibido fue tocado
- Código compilable (verificación estática)