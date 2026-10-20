# Diseño del Servicio Narrativo Data-Driven

**Proyecto:** Villa del Chef
**Fase:** 6 (Prompt Maestro) — Conversión de 40 historias JSON a gameplay real
**Archivo:** `Assets/_Projet/Documentation/DesignProposals/Servicio_Narrativo/diseno_servicio_narrativo.md`
**Estado:** PROPUESTA (no implementado)
**Versión:** 1.0
**Fecha:** 2026-10-19

---

## 1. Contrato de Datos (Clases C# Serializables para JSON + SaveData)

### 1.1. Definición de Episodio Narrativo (JSON de entrada)

```csharp
[Serializable]
public class StoryEpisodeDefinition
{
    public string story_id;                    // Identificador estable: "vdc_story_001".."vdc_story_040"
    public int chapter_index;                  // 1..40
    public string act;                         // "I".."VIII"
    public string act_title;                   // Título del acto
    public string title;                       // Título del episodio
    public string story_status;                // "PROPUESTA_NO_IMPLEMENTADA" | "IMPLEMENTADA" | "TESTEADA" | "APROBADA"

    public RecipeReference recipe;             // Receta real vinculada
    public NarrativeData narrative;            // Diálogos y estructura narrativa
    public GameplayData gameplay;              // Objetivos, condiciones, fallos, recompensas
    public string qa_key;                      // "STORY-001".."STORY-040"
    public string priority;                    // "P0" | "P1" | "P2"
    public List<string> design_deps;           // Dependencias de sistemas existentes
    public List<string> content_safety;        // Validaciones de seguridad
}

[Serializable]
public class RecipeReference
{
    public string recipe_id;                   // ID de RecipeSO (ej. "rec_ensalada_chilena")
    public string recipe_name;
    public int unlock_level;
    public string required_station;
    public int base_cook_seconds;
    public int sell_price_in_game;
    public string description_asset;
    public List<IngredientRef> ingredients_from_recipe_so;
    public string scriptable_object_path;
    public string dish_art_path;
    public string dish_art_reuse_status;
    public string art_category;
}

[Serializable]
public class IngredientRef
{
    public string id;
    public int quantity;
    public bool needs_guid_review;
}

[Serializable]
public class NarrativeData
{
    public string participantes;               // Descripción de personajes (ficticios, sin biografías Friends reales)
    public string time_frame;                  // Marco temporal ficticio
    public string presentation;                // Texto de presentación
    public string conflict;                    // Conflicto narrativo
    public string dialogue_order;              // Diálogo al hacer el pedido
    public string dialogue_complication;       // Diálogo durante complicación
    public string dialogue_success;            // Diálogo en éxito
    public string choice_a;                    // Opción A (ramificación futura)
    public string choice_b;                    // Opción B (ramificación futura)
    public string persistent_consequence;      // Consecuencia persistente (flag narrativa)
    public string dialogue_failure;            // Diálogo en fallo/abandono
    public string recovery;                    // Texto de recuperación para reintento
}

[Serializable]
public class GameplayData
{
    public string core_mechanic;
    public string special_objective;
    public List<string> goals;                 // Objetivos verificables
    public List<string> conditions;            // Condiciones de activación
    public List<string> failures;              // Modos de fallo
    public List<string> reward_plan;           // Plan de recompensas (XP/oro existente + fragmento textual)
}
```

### 1.2. Estado Persistente por Episodio (SaveData)

```csharp
[Serializable]
public class StoryEpisodeState
{
    public string story_id;                    // Clave primaria: "vdc_story_001"
    public int version = 1;                    // Versión del esquema del episodio (migración)
    public EpisodeStatus status = EpisodeStatus.NotStarted; // NotStarted | Active | Completed | Failed
    public string current_order_id;            // ID de comanda vinculada (si está activa)
    public bool rewardClaimed = false;         // ¿Recompensa narrativa ya entregada?
    public long startedTimestampSeconds = 0;   // Cuándo se activó
    public long completedTimestampSeconds = 0; // Cuándo se completó
    public int currentDialogueIndex = 0;       // Índice de diálogo mostrado (anti-repeat)
    public Dictionary<string, object> flags = new Dictionary<string, object>(); // Flags narrativas arbitrarias
}

public enum EpisodeStatus
{
    NotStarted,
    Active,
    Completed,
    Failed
}
```

### 1.3. Extensión de SaveData (Añadir a `SaveData.cs` existente)

```csharp
// En SaveData.cs, añadir al final de la clase SaveData:
[Serializable]
public class SaveData
{
    // ... campos existentes ...

    // NUEVO: Servicio Narrativo (Fase 6)
    public Dictionary<string, StoryEpisodeState> storyEpisodes = new Dictionary<string, StoryEpisodeState>();
    public int storyServiceSchemaVersion = 1;  // Versión del esquema del servicio narrativo
}
```

---

## 2. API del Servicio (`StoryEpisodeService`)

**Ubicación:** `Assets/_Projet/Scripts/Managers/StoryEpisodeService.cs`
**Patrón:** MonoBehaviour Singleton, solo datos (sin lógica de gameplay)

```csharp
public class StoryEpisodeService : MonoBehaviour
{
    public static StoryEpisodeService Instance { get; private set; }

    [Header("Configuration")]
    public TextAsset episodesJson;             // Referencia a historias_40_datos.json

    private Dictionary<string, StoryEpisodeDefinition> _definitions = new();
    private Dictionary<string, StoryEpisodeState> _states = new();

    // ----- Cycle -----
    private void Awake() { /* singleton pattern */ }
    private void Start() { LoadDefinitions(); HydrateFromSave(); }

    // ----- Public API -----

    /// <summary>
    /// Obtiene la definición estática de un episodio por story_id.
    /// </summary>
    public bool TryGetEpisode(string storyId, out StoryEpisodeDefinition def)

    /// <summary>
    /// Verifica si un episodio puede activarse ahora (condiciones de desbloqueo).
    /// Lee: nivel, maestría, misiones previas, flags narrativas, RecipeManager.IsRecipeOrderable.
    /// NO modifica estado.
    /// </summary>
    public bool CanActivate(string storyId, out string reason)

    /// <summary>
    /// Activa el episodio: registra estado Active, genera order_id único, dispara diálogo de introducción.
    /// Requiere CanActivate == true. Idempotente por story_id + versión.
    /// </summary>
    public bool Activate(string storyId, out string orderId, out string introDialogue)

    /// <summary>
    /// Marca el episodio como completado con éxito. Dispara diálogo de éxito, otorga recompensa,
    /// actualiza estado a Completed, rewardClaimed = true, persiste en SaveData.
    /// </summary>
    public void Complete(string storyId, bool success)

    /// <summary>
    /// Obtiene el estado persistente actual de un episodio.
    /// </summary>
    public bool GetState(string storyId, out StoryEpisodeState state)

    /// <summary>
    /// Registra que la recompensa narrativa (fragmento textual / entrada cuaderno) fue reclamada.
    /// Evita duplicados al reanudar partida.
    /// </summary>
    public void RegisterRewardClaimed(string storyId)

    /// <summary>
    /// Obtiene el diálogo apropiado para el momento actual (intro, preparación, éxito, fallo).
    /// Controla anti-repeat vía currentDialogueIndex.
    /// </summary>
    public string GetDialogueForMoment(string storyId, DialogueMoment moment)

    // ----- Internal -----
    private void LoadDefinitions() { /* Parse JSON -> _definitions */ }
    private void HydrateFromSave() { _states = SaveManager.Instance?.CurrentSave?.storyEpisodes ?? new(); }
    private void PersistState(string storyId) { SaveManager.Instance?.MarkDirty(); }
}
```

**Momentos de diálogo (enum):**

```csharp
public enum DialogueMoment
{
    Introduction,      // Al activar (dialogue_order)
    Preparation60,     // Umbral paciencia 60% (dialogue_complication)
    Preparation30,     // Umbral paciencia 30%
    Preparation10,     // Umbral paciencia 10%
    Success,           // Entrega exitosa (dialogue_success)
    Failure,           // Abandono/fallo (dialogue_failure)
    Recovery           // Reintento (recovery)
}
```

---

## 3. Flujo de Activación

```mermaid
flowchart TD
    A[Cliente llega / CustomerManager.SpawnCustomer] --> B{CustomerController.SelectDishFromMenu}
    B --> C[RecipeManager.IsRecipeOrderable(recipe) == true]
    C -->|Sí| D[StoryEpisodeService.CanActivate(story_id)]
    D -->|Condiciones OK| E[StoryEpisodeService.Activate]
    E --> F[Registrar estado Active + order_id único]
    F --> G[Mostrar dialogue_order (Intro)]
    G --> H[Table.RegisterDinerOrder + GameEvents.TriggerCustomerOrdered]
    H --> I[CustomerController.WaitingForFood + Patience Countdown]
    I --> J{Paciencia umbral 60/30/10%}
    J -->|Sí| K[StoryEpisodeService.GetDialogueForMoment PreparationXX]
    K --> L[Mostrar diálogo contextual]
    L --> I
    I --> M{Plato entregado OnCustomerServed true}
    M -->|Sí| N[StoryEpisodeService.Complete success=true]
    N --> O[Diálogo éxito + Recompensa XP/Oro base + Fragmento textual]
    O --> P[Estado Completed, rewardClaimed=true, Persist]
    M -->|No (paciencia 0)| Q[StoryEpisodeService.Complete success=false]
    Q --> R[Diálogo fallo + Sin recompensa narrativa]
    R --> S[Estado Failed, Persist]
    P --> T[SaveManager.SaveGame]
    S --> T
```

### 3.1. Condiciones de Activación (`CanActivate`)

Un episodio se activa **SOLO SI** se cumplen **TODAS**:

| Condición | Verificación | Sistema |
|-----------|--------------|---------|
| Receta desbloqueada y ordenable | `RecipeManager.IsRecipeOrderable(recipeID)` | RecipeManager |
| Nivel de jugador ≥ unlock_level | `ProgressionManager.CurrentLevel >= episode.recipe.unlock_level` | ProgressionManager |
| Maestría prerrequisito (si existe) | `RecipeMasteryManager.GetStars(requiredMasteryRecipeID) >= requiredMasteryStars` | RecipeMasteryManager |
| Misiones previas completadas | `QuestManager.IsQuestCompleted(predecessorQuestID)` | QuestManager |
| Flags narrativas requeridas | `StoryEpisodeState.flags[flagKey] == true` | StoryEpisodeService (estado propio) |
| Episodio no completado ni activo | `state.status == NotStarted` | StoryEpisodeService |
| Versión de esquema compatible | `state.version == currentSchemaVersion` | StoryEpisodeService |

### 3.2. Generación de `order_id` Único

```csharp
string GenerateOrderId(string storyId) => $"{storyId}_order_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{Random.Range(1000,9999)}";
```

### 3.3. Anti-Repeat de Diálogos

- `currentDialogueIndex` en `StoryEpisodeState` rastrea el último diálogo mostrado.
- `GetDialogueForMoment` incrementa el índice y devuelve el diálogo correspondiente.
- Al reanudar partida (`HydrateFromSave`), el índice persiste → no se repiten diálogos.

---

## 4. Tabla de 40 Episodios

| story_id | recipe_id | act | Desbloqueo Principal | Prioridad | Estado Actual |
|----------|-----------|-----|---------------------|-----------|---------------|
| vdc_story_001 | rec_ensalada_chilena | I | Nivel 1, Estación Cocina | P0 | PROPUESTA |
| vdc_story_002 | rec_completo_italiano | I | Nivel 1, Estación Parrilla | P0 | PROPUESTA |
| vdc_story_003 | rec_empanada_queso | I | Nivel 5, Estación Freidora, Masa | P0 | PROPUESTA |
| vdc_story_004 | rec_ave_palta | I | Nivel 3, Estación Cocina | P0 | PROPUESTA |
| vdc_story_005 | rec_barros_jarpa | I | Nivel 3, Estación Parrilla | P0 | PROPUESTA |
| vdc_story_006 | rec_barros_luco | II | Nivel 4, Estación Parrilla, Proveedor Bruno | P1 | PROPUESTA |
| vdc_story_007 | rec_empanada_pino | II | Nivel 6, Estación Horno, Masa + Pino + Huevo | P1 | PROPUESTA |
| vdc_story_008 | rec_asado_parrillero | II | Nivel 8, Estación Parrilla, Validación GUID ingrediente | P1 | PROPUESTA |
| vdc_story_009 | rec_anticuchos | II | Nivel 11, Estación Parrilla, Grupo | P1 | PROPUESTA |
| vdc_story_010 | rec_as_italiano | II | Nivel 2, Estación Parrilla | P1 | PROPUESTA |
| vdc_story_011 | rec_charquican | III | Nivel 7, Estación Cocina, Insumos cocidos | P1 | PROPUESTA |
| vdc_story_012 | rec_cazuela_pollo | III | Nivel 7, Estación Cocina, Múltiples verduras | P1 | PROPUESTA |
| vdc_story_013 | rec_carbonada | III | Nivel 6, Estación Cocina, Cálculo faltantes inventario | P1 | PROPUESTA |
| vdc_story_014 | rec_pantrucas | III | Nivel 9, Estación Cocina, Secuenciación | P1 | PROPUESTA |
| vdc_story_015 | rec_tomatican | III | Nivel 8, Estación Cocina, Estacionalidad opcional | P1 | PROPUESTA |
| vdc_story_016 | rec_humitas | IV | Nivel 10, Estación Cocina, Pastelera choclo | P1 | PROPUESTA |
| vdc_story_017 | rec_pastel_choclo | IV | Nivel 10, Estación Horno, Mesa grupal + rutas | P1 | PROPUESTA |
| vdc_story_018 | rec_porotos_granados | IV | Nivel 8, Estación Cocina, Farming → Inventario → Cocina | P1 | PROPUESTA |
| vdc_story_019 | rec_porotos_con_riendas | IV | Nivel 9, Estación Cocina, Especial del día | P1 | PROPUESTA |
| vdc_story_020 | rec_lentejas_con_longaniza | IV | Nivel 10, Estación Cocina, Cola de pedidos | P1 | PROPUESTA |
| vdc_story_021 | rec_chupe_de_jaiba | V | Nivel 15, Estación Horno, Jaiba + Queso | P1 | PROPUESTA |
| vdc_story_022 | rec_caldillo_de_congrio | V | Nivel 13, Estación Cocina, Tiempo estimado largo | P1 | PROPUESTA |
| vdc_story_023 | rec_empanada_mariscos | V | Nivel 12, Estación Freidora, Fallback menú | P1 | PROPUESTA |
| vdc_story_024 | rec_empanada_camaron_queso | V | Nivel 13, Estación Freidora, Ventana cambio pedido | P1 | PROPUESTA |
| vdc_story_025 | rec_cazuela | V | Nivel 8, Estación Cocina, Grupo recurrente | P1 | PROPUESTA |
| vdc_story_026 | rec_mote_huesillos | VI | Nivel 5, Estación Cocina, Bebida | P1 | PROPUESTA |
| vdc_story_027 | rec_sopaipillas_pasadas | VI | Nivel 3, Estación Cocina, Zapallo + Chancaca | P1 | PROPUESTA |
| vdc_story_028 | rec_roscas | VI | Nivel 6, Estación Freidora, Encargo temporal | P1 | PROPUESTA |
| vdc_story_029 | rec_arroz_con_leche | VI | Nivel 4, Estación Cocina, Colección narrativa | P1 | PROPUESTA |
| vdc_story_030 | rec_leche_asada | VI | Nivel 5, Estación Horno, Estado Closing | P1 | PROPUESTA |
| vdc_story_031 | rec_burger | VII | Nivel 1, Estación Parrilla, Reseña contextual | P2 | PROPUESTA |
| vdc_story_032 | rec_hotdog | VII | Nivel 1, Estación Parrilla, Priorización real | P2 | PROPUESTA |
| vdc_story_033 | rec_fries | VII | Nivel 1, Estación Freidora, Pedidos idénticos | P2 | PROPUESTA |
| vdc_story_034 | rec_pizza | VII | Nivel 1, Estación Horno, Planificación estación | P2 | PROPUESTA |
| vdc_story_035 | rec_steak | VII | Nivel 1, Estación Parrilla, Calidad servicio | P2 | PROPUESTA |
| vdc_story_036 | rec_sushi | VIII | Nivel 1, Estación Cocina, Diversidad carta | P2 | PROPUESTA |
| vdc_story_037 | rec_ramen | VIII | Nivel 1, Estación Cocina, Orden cocina | P2 | PROPUESTA |
| vdc_story_038 | rec_waffle | VIII | Nivel 1, Estación Cocina, Franja desayuno | P2 | PROPUESTA |
| vdc_story_039 | rec_apple_pie | VIII | Nivel 1, Estación Horno, Hitos visuales | P2 | PROPUESTA |
| vdc_story_040 | rec_lemon_pie | VIII | Nivel 1, Estación Horno, Epílogo opcional | P2 | PROPUESTA |

**Total:** 40 episodios (5 P0, 25 P1, 10 P2)

---

## 5. Reglas Anti-Duplicado y Reanudación

### 5.1. Idempotencia por Clave Compuesta

Una entrega narrativa se considera **única** por la tupla:

```
(story_id, order_id, storyEpisodes[story_id].version)
```

- `story_id`: Identificador estable del episodio (ej. `vdc_story_001`)
- `order_id`: ID único de la comanda generada al activar (`vdc_story_001_order_1708459200_1234`)
- `version`: Versión del esquema del episodio (permite migración)

### 5.2. Registro de Recompensa (`RegisterRewardClaimed`)

```csharp
public void RegisterRewardClaimed(string storyId)
{
    if (_states.TryGetValue(storyId, out var state))
    {
        state.rewardClaimed = true;
        state.completedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        state.status = EpisodeStatus.Completed;
        PersistState(storyId);
    }
}
```

### 5.3. Reanudación Tras Cerrar Juego (Carga de Partida)

1. `SaveManager.LoadOrCreateData()` → `MigrateSaveIfNeeded()` → `SaveData.storyEpisodes` cargado.
2. `StoryEpisodeService.HydrateFromSave()` → `_states = SaveData.storyEpisodes`.
3. Al iniciar escena restaurante:
   - Episodios con `status == Active` y `current_order_id` válido → reanudar seguimiento de esa comanda.
   - Episodios con `status == Completed` y `rewardClaimed == true` → **no** volver a mostrar diálogo ni dar recompensa.
   - Episodios con `status == Failed` → disponibles para reintento (nuevo `order_id` al activar).

### 5.4. Migración de Esquema (SaveData.version + StoryEpisodeState.version)

```csharp
// En SaveManager.MigrateSaveIfNeeded, añadir:
if (data.saveVersion < 8) // Nueva versión para servicio narrativo
{
    if (data.storyEpisodes == null) data.storyEpisodes = new Dictionary<string, StoryEpisodeState>();
    // Migración de estados legacy si existieran
    foreach (var kvp in data.storyEpisodes)
    {
        if (kvp.Value.version < 1) kvp.Value.version = 1;
    }
    data.storyServiceSchemaVersion = 1;
    data.saveVersion = 8;
}
```

---

## 6. Puntos de Integración con Sistemas Existentes

### 6.1. Qué LEE el Servicio Narrativo (Solo Lectura)

| Sistema | Datos Leídos | Propósito |
|---------|--------------|-----------|
| `RecipeManager` | `IsRecipeOrderable(recipeID)`, `GetRecipeByID`, `unlockLevel`, `requiredStation` | Validar elegibilidad de receta |
| `ProgressionManager` | `CurrentLevel` | Verificar nivel de desbloqueo |
| `RecipeMasteryManager` | `GetStars(recipeID)`, `GetTotalMasteryStars()` | Verificar maestría prerrequisito |
| `QuestManager` | `IsQuestCompleted(questID)`, `GetMerchantRelationship`, `GetMerchantStoryChapter` | Verificar misiones previas / relaciones |
| `CustomerManager` | `ActiveCustomerCount`, `HasAvailableTables` | Contexto de spawn (indirecto) |
| `SaveManager` | `CurrentSave.storyEpisodes`, `CurrentSave.level`, `CurrentSave.experience` | Hidratación y persistencia |
| `WorldClockManager` | `CurrentInterval`, `IsDailySpecial` | Contexto temporal (opcional) |

### 6.2. Qué ESCRIBE el Servicio Narrativo (Escritura Controlada)

| Sistema | Datos Escritos | Momento |
|---------|----------------|---------|
| `SaveManager.CurrentSave.storyEpisodes` | `StoryEpisodeState` completo | `Activate`, `Complete`, `RegisterRewardClaimed`, migración |
| `SaveManager` | `MarkDirty()` | Tras cualquier cambio de estado |
| **Ningún otro sistema** | — | **El servicio narrativo NO modifica** inventario, recetas, maestría, misiones, economía, ni estado de cliente directamente |

### 6.3. Qué NO TOCA el Servicio Narrativo (Prohibido)

- ❌ `InventoryManager.AddItem/RemoveItem`
- ❌ `EconomyManager.AddCoins/ModifyReputation` (salvo que sea **recompensa base del RecipeSO** vía flujo normal de `CustomerController.Paying`)
- ❌ `RecipeMasteryManager.RecordSuccessfulServing` (lo hace `CustomerController` al servir)
- ❌ `QuestManager.CompleteQuest` / `AcceptArcQuest`
- ❌ `CustomerController.currentState` / `currentPatience` / `orderedDish`
- ❌ `Table.RegisterDinerOrder` / `FulfillDinerOrder` (lo hace `CustomerController` / `KitchenActor`)
- ❌ Spawn/despawn de clientes o trabajadores

### 6.4. Eventos que ESCUCHA (Suscripción Pasiva)

| Evento | Acción del Servicio Narrativo |
|--------|-------------------------------|
| `GameEvents.OnCustomerOrdered` | Si el cliente tiene `order_id` vinculado a episodio activo → confirmar activación |
| `GameEvents.OnCustomerServed` | Si `satisfied == true` y hay episodio activo con ese `order_id` → `Complete(success=true)` |
| `GameEvents.OnCustomerLeft` | Si hay episodio activo con ese cliente y no se sirvió → `Complete(success=false)` |
| `GameEvents.OnRecipeMasteryUpgraded` | Re-evaluar `CanActivate` para episodios en espera por maestría |
| `GameEvents.OnMealIntervalChanged` | Opcional: filtrar episodios por franja horaria (si diseño lo requiere) |
| `GameEvents.OnQuestCompleted` | Re-evaluar `CanActivate` para episodios gated por misiones |

### 6.5. Eventos que EMITE (Notificación a UI/Otros)

```csharp
// En GameEvents.cs (añadir):
public static event Action<string, string> OnStoryEpisodeActivated;      // (storyId, orderId)
public static event Action<string, bool> OnStoryEpisodeCompleted;        // (storyId, success)
public static event Action<string, DialogueMoment, string> OnStoryDialogueReady; // (storyId, moment, text)
```

---

## 7. Pendientes para Turno Unity (Implementación)

### 7.1. EditMode Tests (Validación Estática)

| Test ID | Descripción | Criterio de Pasa |
|---------|-------------|------------------|
| `StoryService_01_UniqueIDs` | Los 40 `story_id` son únicos y siguen patrón `vdc_story_###` | 40 IDs únicos, regex match |
| `StoryService_02_RecipesResolve` | Cada `recipe_id` resuelve a `RecipeSO` válido en `Resources/Recipes` | 40/40 resuelven, `IsRecipeOrderable` true en nivel adecuado |
| `StoryService_03_StatePersists` | `StoryEpisodeState` se serializa/deserializa correctamente en `SaveData` | Round-trip JSON → objeto → JSON idéntico |
| `StoryService_04_VersionMigration` | Migración v7→v8 añade `storyEpisodes` y `storyServiceSchemaVersion` | Save v7 cargado → v8 con diccionario vacío inicializado |
| `StoryService_05_AntiDuplicateKey` | Clave compuesta `(story_id, order_id, version)` es única por episodio | Generación de `order_id` no colisiona en 10k iteraciones |

### 7.2. PlayMode Tests (3 Pilotos: 001, 002, 003)

| Piloto | Episodio | Pasos de Validación |
|--------|----------|---------------------|
| **Piloto 1** | `vdc_story_001` (Ensalada Chilena) | 1. Nueva partida nivel 1<br>2. Spawn cliente → pide ensalada<br>3. `CanActivate` true → `Activate` → diálogo intro<br>4. Preparar tomate+cebolla → cocinar → servir<br>5. `OnCustomerServed(true)` → `Complete(success)`<br>6. Verificar: estado Completed, rewardClaimed=true, XP/oro base otorgados, fragmento textual disponible |
| **Piloto 2** | `vdc_story_002` (Completo Italiano) | 1. Nivel 1, parrilla construida<br>2. Cliente pide completo → `Activate`<br>3. Verificar diálogos en umbrales 60/30/10% paciencia<br>4. Entregar vienesa+palta+tomate+mayo+pan<br>5. `Complete(success)` → recompensa + flag `primera_comanda_completo` |
| **Piloto 3** | `vdc_story_003` (Empanada Queso) | 1. Nivel 5, freidora + masa disponibles<br>2. Cliente (Tomás + vecina) → grupo 2 personas<br>3. `Activate` → diálogo intro con Tomás<br>4. Preparar masa+queso → freír → servir a comensal correcto<br>5. `Complete(success)` → entrada cuaderno "Primera empanada prometida" |

### 7.3. Criterios de Aceptación Comunes (P0/P1)

- [ ] Episodio se activa **solo** si `RecipeManager.IsRecipeOrderable(recipeID) == true`
- [ ] Diálogo de introducción se muestra **una sola vez** por activación (anti-repeat)
- [ ] Diálogos de preparación aparecen en umbrales 60/30/10% paciencia exactos
- [ ] Éxito: `OnCustomerServed(true)` → `Complete(success=true)` → recompensa narrativa + base
- [ ] Fallo: paciencia 0 → `Complete(success=false)` → sin recompensa narrativa, estado Failed
- [ ] Guardar/Cargar: al reanudar, no se repiten diálogos ni recompensas
- [ ] Migración: save v7 → v8 inicializa `storyEpisodes` vacío sin errores

---

## 8. Referencias y Trazabilidad

- **Fuente de datos:** `Assets/_Projet/Resources/Narrative/historias_40_datos.json` (schema_version 1.0)
- **ADR Relacionado:** `Documentation/PlanIntegral2026/plantillas/PLANTILLA_DECISION_ADR.md` (pendiente crear ADR-006 para servicio narrativo)
- **Sistemas base:** HU-001..HU-018 (Comandas/Paciencia) implementados en `CustomerController`, `Table`, `CustomerManager`
- **Eventos base:** `GameEvents.OnCustomerOrdered`, `OnCustomerServed`, `OnCustomerLeft`, `OnRecipeMasteryUpgraded`, `OnMealIntervalChanged`, `OnQuestCompleted`
- **Persistencia:** `SaveManager.SaveData` v7 → v8 (extensión con `storyEpisodes`)

---

## 9. Apéndice: Estructura de Carpetas Requerida

```
Assets/_Projet/
├── Documentation/
│   └── DesignProposals/
│       └── Servicio_Narrativo/
│           ├── diseno_servicio_narrativo.md       (este archivo)
│           └── diseno_servicio_narrativo.md.meta  (Unity meta, folderAsset: yes)
├── Resources/
│   └── Narrative/
│       └── historias_40_datos.json                (fuente de verdad, no modificar)
├── Scripts/
│   └── Managers/
│       └── StoryEpisodeService.cs                 (NUEVO - implementar)
└── Scripts/
    └── Save/
        └── SaveData.cs                            (EXTENDER - añadir storyEpisodes)
```

---

**Fin del documento de diseño.**
