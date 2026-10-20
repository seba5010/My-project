# Cuaderno sin Portada + Reseñas + Memoria del Restaurante — Fase 7

**Fecha**: 2026-10-19  
**Branch**: `feature/f7-notebook-reviews-identity`  
**Commit**: (pendiente — no commit/push por instrucciones)

---

## Resumen de Implementación

Se han implementado tres sistemas narrativos y de memoria persistente para el restaurante, alineados con **VDC-EXP-006-DEL** (Expansión Narrativa) y la visión cozy de *Villa del Chef*:

| Sistema | Archivo | Líneas | Estado |
|---------|---------|--------|--------|
| **NotebookService** (Cuaderno sin portada) | `Assets/_Projet/Scripts/Narrative/NotebookService.cs` | ~380 | ✅ Completo |
| **ReviewService** (Reseñas de clientes) | `Assets/_Projet/Scripts/Restaurant/ReviewService.cs` | ~480 | ✅ Completo |
| **RestaurantIdentityEvaluator** (Memoria/Identidad) | `Assets/_Projet/Scripts/Restaurant/RestaurantIdentityEvaluator.cs` | ~550 | ✅ Completo |

**Migración SaveData**: v9 → v10 implementada en `SaveManager.cs` y `SaveData.cs`.

---

## 1. NotebookService — Cuaderno sin Portada

### Diseño
- **Singleton** `DontDestroyOnLoad` en namespace `VillaDelChef.Narrative`.
- 5 páginas base (`NotebookPage`) con `pageId` canónicos `vc_nota_01`..`vc_nota_05`.
- Cada página: `title`, `content` (ficción chilena, 1-2 párrafos), `unlockCondition` (legible), `unlockedDay`, `isUnlocked`, `illustrationSpritePath` (opcional).
- Persistencia: `SaveData.notebookPages: Dictionary<string, NotebookPage>`.

### Páginas (alineadas con VDC-EXP-006-DEL)

| PageId | Título | Condición de Desbloqueo | Contenido Narrativo |
|--------|--------|-------------------------|---------------------|
| `vc_nota_01` | **El Primer Acuerdo** | Primera compra a Elena (`merchantRelationships["elena"] > 0`) | Elena llega con choclos y palta; primer pastel de choclo servido a un viajero que dice "Esto sabe a casa". |
| `vc_nota_02` | **Sabores del Valle** | Primera receta regional servida (cazuela, pastel de choclo, charquicán, porotos granados, carbonada) | Cazuela en paila de greda; arriero prueba y dice "Así la hacía mi abuela. Así sabe el valle". |
| `vc_nota_03` | **El Forjador de Cucharas** | Arco Bruno completado (`merchantStoryChapters["bruno"] >= 3`) | Bruno forja cucharón de cobre; "Para que no se te queme el guiso". El valle no se cocina con prisa, se forja. |
| `vc_nota_04` | **La Mesa de los Habituales** | Turno comunitario cerrado (5+ habituales servidos en un día) | Conny, Tomás, la pareja del jueves, Alex el niño. "No son clientes. Son el pulso del restaurante". |
| `vc_nota_05` | **La Quinta Estrella** | Primera receta en alcanzar 5★ maestría (`RecipeMasteryManager.GetStars >= 5`) | 40 servicios; memoria muscular; completó italiano perfecto; "El valle entero cabe en este plato". |

### Integración con Eventos
- `GameEvents.OnRecipeMasteryUpgraded` → `TryUnlockPages()`
- `GameEvents.OnQuestCompleted` → `TryUnlockPages()`
- `GameEvents.OnCustomerServed` → cuenta habituales para `vc_nota_04` (usa campos auxiliares `communityShiftServedToday`, `communityShiftCompletedDay` en `SaveData`)
- `GameEvents.OnMerchantRelationshipChanged` → `TryUnlockPages()`
- `GameEvents.OnCharacterStoryProgressed` → `TryUnlockPages()`

### API Pública
```csharp
NotebookService.Instance.GetUnlockedPages()      // List<NotebookPage> ordenadas
NotebookService.Instance.GetPageContent(pageId)  // NotebookPage o null
NotebookService.Instance.IsPageUnlocked(pageId)  // bool
NotebookService.Instance.UnlockPage(pageId)      // manual (testing)
NotebookService.Instance.GetAllPages()           // IReadOnlyDictionary (debug)
```

---

## 2. ReviewService — Reseñas de Clientes Ficticios

### Diseño
- **Singleton** en namespace `VillaDelChef.Restaurant`.
- Generación **determinística basada en métricas reales** — sin IA runtime, sin reputación extra.
- **Máx 3 reseñas por turno (día de juego)**, máx 10 almacenadas (últimas).
- Idempotente: misma partida → mismas reseñas (salvo aleatoriedad de selección de texto).

### Estructura `Review`
```csharp
reviewId, authorFictionalName, text (es-CL, 1-2 líneas), rating (1-5),
triggerCondition, dayGenerated, recipeId, waitTimeSeconds,
satisfactionRatio, freshIngredients, tableClean
```

### Triggers de Generación (en `OnCustomerServed` / `OnCustomerLeft`)

| Trigger | Condición | Rating típico |
|---------|-----------|---------------|
| `tiempo espera < 30s` | `waitTime < 30f` | 4-5★ |
| `ingrediente fresco` | Ingrediente `Cultivable` con stock > 0 | 4-5★ |
| `mesa limpia` | `tableState != Dirty && !needsCleaning` | 4★ |
| `servicio impecable` | `satisfactionRatio > 0.8f` | 5★ |
| `buena experiencia` | fallback | 3-4★ |
| `cliente se fue sin comer` | `OnCustomerLeft` (15% chance) | 1★ |

### Probabilidad de Generación
- Base 25% + satisfacción (hasta +35%) + espera corta (+20% si <30s, +10% si <60s) + fresco (+15%) + mesa limpia (+5%).
- Clamp 0-1.

### Persistencia
- `SaveData.reviews: List<Review>` (orden descendente por día).

### API Pública
```csharp
ReviewService.Instance.GetReviewsForPhone()      // List<Review> máx 10 (para UI teléfono)
ReviewService.Instance.GetAllReviews()           // IReadOnlyList<Review> (debug)
ReviewService.Instance.GetReviewsGeneratedToday()// int
ReviewService.Instance.ForceGenerateTestReview() // testing
```

---

## 3. RestaurantIdentityEvaluator — Memoria/Identidad del Restaurante

### Diseño
- **Singleton** en namespace `VillaDelChef.Restaurant`.
- Se recalcula **al cerrar turno** (`RestaurantOperatingManager.OnOperatingPhaseChanged → Closing`).
- Analiza: `RecipeMasteryManager`, `ProgressionManager`, `RegularCustomerService`, `SaveData`, `WorldClockManager`.
- Produce `IdentityProfile` con estilo dominante, métricas, título narrativo y decoraciones desbloqueadas.

### Enum `RestaurantStyle`
| Estilo | Descripción | Decoraciones Desbloqueadas |
|--------|-------------|----------------------------|
| `Familiar` | Familias, grupos, mesas grandes, platos compartidos | `decor_familiar_banner`, `decor_kids_corner`, `decor_large_table_set` |
| `Tradicional` | Recetas patrimoniales (cazuelas, pasteles, charquicán) | `decor_clay_pot_display`, `decor_wooden_spoon_wall`, `decor_traditional_chalkboard` |
| `Agil` | Servicio rápido, once/completos, tiempo bajo | `decor_speed_bell`, `decor_counter_stools`, `decor_chalkboard_express` |
| `HuertoRegional` | Ingredientes de huerta propia, farm-to-table | `decor_herb_drying_rack`, `decor_seed_shelf`, `decor_farmers_basket` |
| `Mixto` | Equilibrio sin dominancia clara | `decor_welcome_sign` |

### Métricas Recopiladas (`IdentityProfile.metrics`)

| Clave | Tipo | Descripción |
|-------|------|-------------|
| `traditionalRecipesRatio` | float 0-1 | % platos tradicionales (cazuela, pastel choclo, charquicán, porotos, carbonada, lentejas, asado, costillar) |
| `fastRecipesRatio` | float 0-1 | % platos rápidos (completos, churrascos, empanadas, sopaipillas, mote, pan, hallulla, dobla, ave palta) |
| `gardenRecipesRatio` | float 0-1 | % platos con ingredientes de huerta (pastel choclo, porotos, charquicán, cazuela, carbonada, ensalada, pebre, chancho piedra) |
| `regionalRecipesRatio` | float 0-1 | % recetas regionales Elqui (pastel choclo, cazuela, charquicán, porotos, carbonada, chupe locos, pisco sour, papaya) |
| `avgServiceTimeMinutes` | float | Tiempo promedio cocción (min) ponderado por servicios |
| `tableCompletionRate` | float 0-1 | Estimación % mesas completadas (basado en `customersServedTotal`) |
| `regularCustomerRate` | float 0-1 | % visitas de clientes reconocidos (`RegularCustomerProfile.IsRecognized`) |
| `totalDishesServed` | int | Total platos servidos en el turno (acumulado) |
| `uniqueRecipesServed` | int | Variedad de recetas distintas servidas |
| `currentLevel` | int | Nivel jugador |
| `currentDay` | int | Día de partida |
| `totalMasteryStars` | int | Estrellas maestría totales |
| `masteredRecipesCount` | int | Recetas 5★ |

### Lógica de Dominancia (umbrales)
- `DOMINANT_THRESHOLD = 0.40` (40%)
- `STRONG_THRESHOLD = 0.55` (55%)
- Prioridad: **Familiar** (habituales ≥0.4 + completación ≥0.75 + variedad ≥5) → **Tradicional** (tradicional+regional ≥0.5) → **HuertoRegional** (huerta+regional ≥0.5) → **Agil** (rápido + tiempo ≤5min) → **Mixto**.

### Títulos Narrativos (ejemplos)
- `Familiar`: "El Rincón de los Habituales" (≥60% habituales), "La Gran Mesa del Valle" (nivel ≥20), "Casona Familiar del Elqui"
- `Tradicional`: "Guardiana de la Tradición Elquina" (★≥30), "La Olla del Abuelo" (regional ≥60%), "Sabores Ancestrales de Vicuña"
- `Agil`: "El Relámpago de la Once" (tiempo ≤3min), "Esquina Rápida del Elqui" (rápido ≥70%), "Servicio Expreso Vicuña"
- `HuertoRegional`: "De la Huerta a la Mesa" (huerta ≥60%), "Cosecha Propia del Valle" (día ≥30), "Cocina de Huerta Elquina"
- `Mixto`: "Casona Gastronómica de Vicuña" (nivel ≥25), "Restaurante del Buen Comer" (nivel ≥15), "Mesón del Camino" (nivel ≥8), "Casona Inicial del Elqui"

### Persistencia
- `SaveData.restaurantIdentity: IdentityProfile` (incluye `unlockedDecorIds` acumulativos).

### API Pública
```csharp
RestaurantIdentityEvaluator.Instance.GetIdentity()           // IdentityProfile (recalcula si vacío)
RestaurantIdentityEvaluator.Instance.ForceReevaluate()       // IdentityProfile (forzar)
RestaurantIdentityEvaluator.Instance.GetDominantStyle()      // RestaurantStyle
RestaurantIdentityEvaluator.Instance.GetTitle()              // string
RestaurantIdentityEvaluator.Instance.GetUnlockedDecorIds()   // List<string>
RestaurantIdentityEvaluator.Instance.IsDecorUnlocked(id)     // bool
```

---

## 4. Migración SaveData v9 → v10

### SaveData.cs — Nuevos Campos
```csharp
// Cuaderno Narrativo
[SerializeField] public Dictionary<string, NotebookPage> notebookPages = new();

// Reseñas
[SerializeField] public List<Review> reviews = new();

// Identidad Restaurante
[SerializeField] public IdentityProfile restaurantIdentity = new();

// Tracking turno comunitario (vc_nota_04)
public long communityShiftCountDay = 0;
public int communityShiftServedToday = 0;
public long communityShiftCompletedDay = 0;
```

### SaveManager.cs — Migración
```csharp
if (data.saveVersion < 10)
{
    if (data.notebookPages == null) data.notebookPages = new Dictionary<string, NotebookPage>();
    if (data.reviews == null) data.reviews = new List<Review>();
    if (data.restaurantIdentity == null) data.restaurantIdentity = new IdentityProfile();
    // campos auxiliares ya inicializan en 0 por defecto
    Debug.Log("[SaveManager] Migración v9→v10 completada...");
}
```

### Callbacks Save/Load Registrados
Cada servicio se suscribe en su `Start()`:
```csharp
SaveManager.Instance.OnSaveGame += OnSaveGame;
SaveManager.Instance.OnLoadGame += OnLoadGame;
```

---

## 5. Validación de Compilación

```bash
dotnet build Assembly-CSharp.csproj
# Resultado: Compilación correcta. 0 Errores, 4 Advertencias (pre-existentes).
```

Las advertencias son pre-existentes en el código base:
- `MiseEnPlacePlanner.cs`: variable `interval` asignada no usada
- `RegularCustomerService.cs`: campo `_hydrated` asignado no usado
- `ChefSpecialService.cs`: campo `_hydrated` asignado no usado
- `RestaurantIdentityEvaluator.cs`: UAC1015 dictionary sin `[SerializeField]` (intencional: se serializa vía `SaveData`)

---

## 6. Próximos Pasos (Fuera de Alcance Esta Fase)

1. **UI Cuaderno**: Panel en `PhoneUIController` o nuevo modal para leer páginas desbloqueadas.
2. **UI Reseñas**: Tarjetas en `PhoneUIController` (sección "Reseñas") usando `ReviewService.GetReviewsForPhone()`.
3. **UI Identidad**: Pestaña "Identidad" en `OrderBoardUI` y HUD principal mostrando `GetTitle()` + `GetDominantStyle()` + decoraciones.
4. **Decoraciones Visuales**: Prefabs/Sprites para los 13 `decor_*` IDs desbloqueables.
5. **Ilustraciones Cuaderno**: Sprites en `Assets/_Projet/Art/UI/Notebook/` para `illustrationSpritePath`.

---

## 7. Archivos Modificados

| Archivo | Cambio |
|---------|--------|
| `Assets/_Projet/Scripts/Narrative/NotebookService.cs` | **NUEVO** — Cuaderno narrativo |
| `Assets/_Projet/Scripts/Restaurant/ReviewService.cs` | **NUEVO** — Sistema de reseñas |
| `Assets/_Projet/Scripts/Restaurant/RestaurantIdentityEvaluator.cs` | **NUEVO** — Evaluador de identidad |
| `Assets/_Projet/Scripts/Save/SaveData.cs` | +3 campos dict/list + 3 campos auxiliares + using `VillaDelChef.Narrative` |
| `Assets/_Projet/Scripts/Save/SaveManager.cs` | `CURRENT_SAVE_VERSION = 10`, migración v9→v10, +usings `Narrative`/`Restaurant` |
| `Assembly-CSharp.csproj` | +3 entradas `<Compile Include>` para nuevos archivos |

---

**Fin del entregable** — Listo para revisión y pruebas en Unity Editor.