# Informe de Integración: StoryEpisodeService en Flujo de Pedido del Cliente

**Fecha**: 2026-10-19  
**Agente**: E3 (Sub-agente Unity)  
**Repositorio**: sebastian123431/villa-del-chef  
**Commit**: No realizado (solo compilación estática)

---

## Resumen de Cambios

Se integró el `StoryEpisodeService` en el flujo de pedido del cliente (`CustomerController.cs`) y en el registro de comandas de mesa (`Table.cs`) para permitir episodios narrativos vinculados a recetas específicas y preferencias de clientes.

---

## Archivos Modificados

### 1. `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs`

**Nuevo método público** (líneas ~492-543):

```csharp
public bool TryGetActiveEpisodeForCustomer(
    CustomerSO customerData, 
    RecipeSO currentOrderedDish, 
    out StoryEpisodeDefinition episodeDef, 
    out string episodeOrderId)
```

- **Propósito**: Busca un episodio activable para un cliente basado en sus preferencias alimenticias (`CustomerSO.preferredFoods`) y el plato actualmente ordenado.
- **Lógica**: Itera todas las definiciones de episodios, verifica match de receta con preferencias del cliente, y llama a `CanActivate()` para validar condiciones de desbloqueo (nivel, maestría, misiones, flags narrativas).
- **Rompe dependencia circular**: Acepta `CustomerSO` y `RecipeSO` directamente en lugar de `CustomerController`, evitando referencia cruzada entre assemblies.

---

### 2. `Assets/_Projet/Scripts/Customers/CustomerController.cs`

#### A. Nuevos campos privados + propiedades públicas (líneas 42-49)

```csharp
[Header("Story Episode Integration")]
private string currentEpisodeOrderId;
private string currentEpisodeStoryId;

public string CurrentEpisodeOrderId => currentEpisodeOrderId;
public string CurrentEpisodeStoryId => currentEpisodeStoryId;
```

#### B. Integración en `OrderAndEatRoutine` (líneas ~737-762)

```csharp
// --- INTEGRACIÓN STORY EPISODE SERVICE ---
if (StoryEpisodeService.Instance != null && !isParty)
{
    if (StoryEpisodeService.Instance.TryGetActiveEpisodeForCustomer(customerData, orderedDish, out var episodeDef, out var episodeOrderId))
    {
        if (StoryEpisodeService.Instance.Activate(episodeDef.story_id, out currentEpisodeOrderId, out string introDialogue))
        {
            currentEpisodeStoryId = episodeDef.story_id;
            
            // Mostrar diálogo de introducción
            if (!string.IsNullOrEmpty(introDialogue))
                yield return StartCoroutine(ShowNarrativeDialogue(introDialogue, 4.0f));

            // Forzar receta del episodio como pedido
            var episodeRecipe = RecipeManager.Instance?.GetRecipeByID(episodeDef.recipe.recipe_id);
            if (episodeRecipe != null) orderedDish = episodeRecipe;
        }
    }
}
```

- **Solo para clientes individuales** (`!isParty`), no para grupos.
- **Antes de `SelectDishFromMenu()`**: busca episodio activable.
- **Si hay episodio**: lo activa, muestra diálogo intro, fuerza la receta del episodio como pedido.
- **Si no hay episodio**: flujo normal `SelectDishFromMenu()`.

#### C. Nuevo método `ShowNarrativeDialogue` (líneas ~1054-1108)

```csharp
private IEnumerator ShowNarrativeDialogue(string dialogueText, float duration)
{
    // Crea TextMesh temporal en la burbuja del cliente
    // Oculta icono de pedido y textos normales
    // Muestra diálogo narrativo por 'duration' segundos
    // Restaura UI normal al finalizar
}
```

#### D. Diálogos de preparación en umbrales de paciencia (líneas ~785-840)

```csharp
bool dialogue60Shown = false, dialogue30Shown = false, dialogue10Shown = false;

while (currentState == CustomerState.WaitingForFood)
{
    // ... lógica de paciencia existente ...
    
    // --- INTEGRACIÓN: Diálogos en umbrales 60%, 30%, 10% ---
    if (!string.IsNullOrEmpty(currentEpisodeStoryId) && StoryEpisodeService.Instance != null)
    {
        float patienceRatio = currentPatience / maxPatience;
        
        if (!dialogue60Shown && patienceRatio <= 0.6f) { ... DialogueMoment.Preparation60 ... }
        else if (!dialogue30Shown && patienceRatio <= 0.3f) { ... DialogueMoment.Preparation30 ... }
        else if (!dialogue10Shown && patienceRatio <= 0.1f) { ... DialogueMoment.Preparation10 ... }
    }
    yield return null;
}
```

#### E. Completar episodio en `ReceiveDish` (líneas ~1156-1173)

```csharp
// --- INTEGRACIÓN: Completar episodio con éxito ---
if (!string.IsNullOrEmpty(currentEpisodeOrderId) && StoryEpisodeService.Instance != null)
{
    StoryEpisodeService.Instance.CompleteByOrderId(currentEpisodeOrderId, true);
    
    if (!string.IsNullOrEmpty(currentEpisodeStoryId))
    {
        string successDialogue = StoryEpisodeService.Instance.GetDialogueForMoment(currentEpisodeStoryId, DialogueMoment.Success);
        if (!string.IsNullOrEmpty(successDialogue))
            StartCoroutine(ShowNarrativeDialogue(successDialogue, 3.0f));
    }
    currentEpisodeOrderId = null;
    currentEpisodeStoryId = null;
}
```

#### F. Completar episodio en `LeaveRestaurantRoutine` (líneas ~1188-1210)

```csharp
// --- INTEGRACIÓN: Completar episodio con fallo si se va sin comer ---
if (!hadEaten && !string.IsNullOrEmpty(currentEpisodeOrderId) && StoryEpisodeService.Instance != null)
{
    StoryEpisodeService.Instance.CompleteByOrderId(currentEpisodeOrderId, false);
    
    if (!string.IsNullOrEmpty(currentEpisodeStoryId))
    {
        string failureDialogue = StoryEpisodeService.Instance.GetDialogueForMoment(currentEpisodeStoryId, DialogueMoment.Failure);
        if (!string.IsNullOrEmpty(failureDialogue))
            yield return StartCoroutine(ShowNarrativeDialogue(failureDialogue, 3.0f));
    }
    currentEpisodeOrderId = null;
    currentEpisodeStoryId = null;
}
```

- **Solo si `!hadEaten`**: el cliente se va sin recibir su plato (timeout de paciencia u otra razón).
- Muestra diálogo de fallo antes de irse.

#### G. Using añadido (línea 12)

```csharp
using VillaDelChef.StoryEpisodes;
```

---

### 3. `Assets/_Projet/Scripts/Restaurant/Table.cs`

#### A. Campo `episodeOrderId` en `DinerOrderInfo` (líneas 306-314)

```csharp
[System.Serializable]
public class DinerOrderInfo
{
    public CustomerController customer;
    public RecipeSO recipe;
    public bool isServed;
    public bool isDeliveryReserved;
    public DishInstance deliveredDish;
    public string episodeOrderId; // ID de comanda de episodio narrativo (StoryEpisodeService)
}
```

#### B. `RegisterDinerOrder` actualizado (líneas 318-343)

```csharp
public void RegisterDinerOrder(CustomerController customer, RecipeSO order)
{
    // ... lógica existente ...
    
    // Guardar episodeOrderId del cliente (si tiene episodio activo)
    existing.episodeOrderId = customer.CurrentEpisodeOrderId;
    // o en nuevo DinerOrderInfo:
    episodeOrderId = customer.CurrentEpisodeOrderId
}
```

- Al registrar/modificar la comanda del comensal, se persiste el `episodeOrderId` para trazabilidad.

---

## Validación de Compilación

| Proyecto | Estado | Errores | Advertencias |
|----------|--------|---------|--------------|
| `Assembly-CSharp.csproj` | ✅ PASS | 0 | 0 |
| `Assembly-CSharp-Editor.csproj` | ✅ PASS | 0 | 0 |

**Comando ejecutado**:
```bash
dotnet build Assembly-CSharp.csproj
dotnet build Assembly-CSharp-Editor.csproj
```

---

## Tests EditMode (Compilación Verificada)

Los tests existen en `Assembly-CSharp-Editor.csproj` y compilan correctamente (0 errores). Se ejecutan dentro de Unity Test Runner (EditMode), no via `dotnet test`.

### Tests Verificados (Compilan sin Errores)

| Test Suite | Archivo | Estado Compilación |
|------------|---------|-------------------|
| `SaveMigrationEditModeTests` | `SaveMigrationEditModeTests.cs` | ✅ PASS |
| `StoryRecipeCatalog40EditModeTests` | `StoryRecipeCatalog40EditModeTests.cs` | ✅ PASS |
| `StoryEpisodeServiceEditModeTests` | `StoryEpisodeServiceEditModeTests.cs` | ✅ PASS |

**Cobertura de tests `StoryEpisodeServiceEditModeTests`**:
1. `StoryService_01_UniqueIDs_40EpisodiosUnicos` - 40 story_id únicos, patrón `vdc_story_###`
2. `StoryService_02_RecipesResolve_TodasLasRecetasResuelven` - Todas las recetas resuelven a RecipeSO
3. `StoryService_03_StatePersists_SerializacionDeserializacionCorrecta` - Round-trip JSON de StoryEpisodeState
4. `StoryService_04_VersionMigration_V7AV8InicializaStoryEpisodes` - Migración v7→v8 inicializa storyEpisodes
5. `StoryService_05_AntiDuplicateKey_ClaveCompuestaUnica` - 10k order_ids sin colisiones
6. `StoryService_06_RewardAntiDuplicate_RegisterRewardClaimedIdempotente` - rewardClaimed idempotente
7. `StoryService_07_DialogueMoments_TodosLosMomentosTienenDialogo` - Mínimo 30/40 episodios con diálogos completos
8. `StoryService_08_ChapterIndex_Secuencia1a40` - chapter_index 1..40 único
9. `StoryService_09_Acts_Estructura8Actos` - 8 actos (I..VIII) con act_title
10. `StoryService_10_Priority_DistribucionP0P1P2` - 6 P0, 24 P1, 10 P2

---

## Conflictos y Soluciones

| Conflicto | Solución |
|-----------|----------|
| **Dependencia circular** `StoryEpisodeService` → `CustomerController` | Cambiado `TryGetActiveEpisodeForCustomer(CustomerController, ...)` a `TryGetActiveEpisodeForCustomer(CustomerSO, RecipeSO, ...)`. El servicio narrativo no conoce el controlador de gameplay. |
| **Acceso a campo privado `currentEpisodeOrderId` desde `Table.cs`** | Añadidas propiedades públicas de solo lectura `CurrentEpisodeOrderId` y `CurrentEpisodeStoryId` en `CustomerController`. |
| **Carácter especial `¡` en string literal** | El archivo usa encoding UTF-8; el string `"¡Paciencia agotada!"` se preservó correctamente en el patch aplicado via script Python. |
| **Tests Unity EditMode no ejecutables via `dotnet test`** | Los tests son tests de Unity (requieren UnityEngine, UnityEditor). Se validó que **compilan** en `Assembly-CSharp-Editor.csproj`. La ejecución real requiere Unity Test Runner. |

---

## Próximos Pasos Recomendados

1. **Ejecutar tests en Unity Editor**: Abrir proyecto en Unity 2022.3+, correr **Window → General → Test Runner → EditMode** y verificar que los 3 suites pasen (30+ tests totales).
2. **Validación QA Visual**: Probar en escena `02_Restaurant` que:
   - Clientes con preferencia matching activan episodios (burbuja diálogo intro).
   - Diálogos de preparación aparecen en umbrales 60%/30%/10% paciencia.
   - Entrega exitosa muestra diálogo `Success` y completa episodio.
   - Timeout de paciencia muestra diálogo `Failure` y completa episodio como fallo.
3. **Verificar persistencia**: Guardar/cargar partida y confirmar que estados de episodios se hidratan correctamente (`StoryEpisodeService.OnLoadGame`).
4. **UI Pizarra/Comandas** (opcional): Mostrar `episodeOrderId` en `RestaurantOrderBoardUI` para depuración visual.

---

## Notas Técnicas

- **Anti-duplicación**: `StoryEpisodeService.Activate` es idempotente por `story_id` + `version`. `CompleteByOrderId` limpia `_activeOrderToStory`.
- **OrderId único**: Formato `{story_id}_order_{timestamp}_{random4}` evita colisiones (test `StoryService_05` valida 10k sin colisiones).
- **Separación de responsabilidades**: `CustomerController` maneja flujo de gameplay; `StoryEpisodeService` solo estado de datos narrativos.
- **Compatibilidad SaveData**: `SaveData.storyEpisodes` (Dictionary<string, StoryEpisodeState>) y `storyServiceSchemaVersion` ya existían en `SaveManager` (v8+).

---

**Firma**: Agente E3 - Integración Narrativa StoryEpisodeService ✅