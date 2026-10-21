# Story Campaign UI — Libro de Historias

**Fecha:** 2026-10-20  
**Commits:** Sin commit (turno Unity disponible, solo creación de archivos)  
**Estado:** ✅ Compilación exitosa (0 errores, 0 warnings en ambos ensamblajes)

---

## Resumen de Implementación

Se han creado **4 archivos C#** para el sistema de UI de Campaña Narrativa ("Libro de Historias") que permite al jugador navegar, consultar y dar seguimiento a las 40 historias narrativas (HU-017, VC-E03, VC-E13, VC-E14, VC-E23, VC-E24).

---

## Archivos Creados

### 1. `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs`
**Panel principal singleton** accesible desde Misiones/Teléfono (pestaña "Historias/Libro").

**Características:**
- **3 Pestañas principales:**
  - **Actos I–VIII**: Lista agrupada por acto con header de progreso (% completado del acto)
  - **Progreso**: Cuaderno de viaje (páginas desbloqueadas via `NotebookService`), Identidad del restaurante (estilo dominante, título narrativo, métricas, decoraciones desbloqueadas via `RestaurantIdentityEvaluator`), Reseñas (placeholder)
  - **Especiales**: Chef Specials + Radio Local (estructura preparada para contenido futuro)

- **Lista de historias** por acto con:
  - `story_id`, título, acto, capítulo, receta vinculada
  - Estado visual: Bloqueada (gris) / Disponible (naranja) / Activa (azul) / Completada (verde)
  - % progreso calculado por `StoryProgressTracker`
  - Miniatura del plato (finishedDishSprite/icon)
  - Botón 48px touch-target para abrir detalle

- **Integración completa:**
  - `StoryEpisodeService.GetAllEpisodes()` / `GetEpisodesByAct()` / `TryGetEpisode()`
  - `StoryProgressTracker.GetStoryProgress()`, `IsStoryUnlocked()`, `GetActProgress()`
  - `NotebookService.GetUnlockedPages()`
  - `RestaurantIdentityEvaluator.GetIdentity()`

- **Responsive & Accesibilidad:**
  - SafeAreaFitter automático
  - Cálculo de tamaño responsive 16:9/20:9 (máx 600x800, márgenes 24px)
  - Botones mínimos 44-48px (LayoutElement.minHeight)
  - ScrollRect en todas las pestañas
  - Cierre inmediato con ESC / click fuera (CanvasGroup fade 0.15s/0.1s)
  - Panel se trae al frente (SetAsLastSibling)

- **Estilos:** `UIDesignTheme` (paleta madera/pergamino/ámbar), `UIFontHelper` (Fredoka-Bold + sombra direccional), `JuicyButton` feedback táctil.

---

### 2. `Assets/_Projet/Scripts/UI/StoryDetailUI.cs`
**Panel de detalle independiente** (reutilizable standalone o integrado en StoryCampaignUI).

**Campos mostrados:**
- Título de la historia + Acto/Capítulo
- Receta vinculada (nombre + nivel de desbloqueo)
- Diálogo de introducción (`narrative.dialogue_order`)
- Objetivos verificables (`gameplay.goals`)
- Progreso: estado (Bloqueada/Disponible/En curso/Completada/Fallida) + % numérico
- Recompensas narrativas (`gameplay.reward_plan`)
- Condición de desbloqueo (razón legible si está bloqueada)
- Arte del plato (finishedDishSprite/icon con preserveAspect)

**Comportamiento:**
- Singleton con `DontDestroyOnLoad`
- Fade in/out animado (CanvasGroup)
- Cierre con ESC
- SafeAreaFitter
- ScrollRect para contenido largo
- Método `Open(string storyId)` + `RefreshDisplay()` para actualización en vivo

---

### 3. `Assets/_Projet/Scripts/Narrative/StoryProgressTracker.cs`
**Servicio singleton (DontDestroyOnLoad)** de cálculo de progreso y desbloqueos.

**API Pública:**
```csharp
float GetStoryProgress(string storyId)        // 0-100%
bool IsStoryUnlocked(string storyId, out string reason)
float GetActProgress(string act)              // % historias completadas del acto
int GetActCompletedCount(string act)
int GetActTotalCount(string act)
void ForceRefresh()
```

**Algoritmo de progreso (pesos configurables en Inspector):**
| Componente | Peso | Descripción |
|------------|------|-------------|
| Estado del episodio | 40% | NotStarted=0%, Active=50%, Completed=90-100%, Failed=25% |
| Páginas de cuaderno | 20% | Páginas relacionadas por acto/receta vs total |
| Identidad restaurante | 20% | Match entre estilo dominante y temática del acto |
| Maestría receta | 20% | Estrellas de la receta vinculada / 5 |

**Desbloqueo (`IsStoryUnlocked`):**
1. Ya activa/completada → true
2. `StoryEpisodeService.CanActivate()` → valida nivel, maestría, quests previas, flags narrativas
3. Acto anterior completado (para no-P0) → al menos 1 historia completada en acto previo

**Utilidades privadas:**
- `GetActIndex(roman)` → I=0..VIII=7
- `GetPreviousAct(act)` → "II"→"I", etc.
- `IsPageRelatedToStory()` → mapeo páginas cuaderno ↔ actos

---

### 4. `Assets/_Projet/Scripts/Core/Editor/StoryCampaignUIEditModeTests.cs`
**Tests EditMode (Unity Test Runner)** — 18 tests cubriendo:

| Test | Qué Verifica |
|------|--------------|
| `StoryCampaignUI_HasActTabs` | Enum `Tab` con Acts/Progress/Specials |
| `StoryCampaignUI_TabEnumHasCorrectValues` | Valores 0,1,2 correctos |
| `StoryProgressTracker_CalculatesProgress` | Pesos suman 1.0, métodos públicos existen |
| `StoryProgressTracker_WeightsSumToOne` | Suma de pesos = 1.0 |
| `StoryDetailUI_ShowsRequiredFields` | 14 campos UI + 5 métodos públicos |
| `StoryCampaignUI_HasRequiredPublicMethods` | Open/Close/Toggle/SwitchTab/Refresh/OnClick |
| `StoryCampaignUI_StoryListItemUI_HasRequiredFields` | 8 campos + Initialize/RefreshDisplay |
| `StoryEpisodeDefinition_HasRequiredFieldsForUI` | story_id, chapter_index, act, title, recipe, narrative, gameplay |
| `StoryEpisodeService_HasRequiredPublicAPI` | TryGetEpisode, CanActivate, GetState, GetActivatableEpisodes |
| `NotebookService_HasRequiredPublicAPI` | GetUnlockedPages, GetPageContent, IsPageUnlocked, GetAllPages |
| `RestaurantIdentityEvaluator_HasRequiredPublicAPI` | GetIdentity, GetDominantStyle, GetTitle, GetUnlockedDecorIds, IsDecorUnlocked, ForceReevaluate |
| `StoryEpisodeLoader_HasRequiredIndexes` | GetEpisodesByRecipeId, GetEpisodesByAct, GetAvailableActs, ValidateAllDefinitions |
| `EpisodeStatus_EnumHasExpectedValues` | NotStarted/Active/Completed/Failed |
| `DialogueMoment_EnumHasExpectedValues` | 7 momentos narrativos |
| `StoryEpisodeState_SerializableFields` | 10 campos + GetFlag/SetFlag |
| `UIDesignTheme_HasRequiredTokens` | 11 colores + 5 métricas |
| `UIFontHelper_HasRequiredMethods` | 7 métodos estáticos |
| `UIScrollHelper_HasEnsureScrollRectSetup` | Método estático existe |
| `SafeAreaFitter_Exists` | Componente con RequireComponent(RectTransform) |
| `GameEvents_HasRequiredStoryEvents` | 9 eventos que StoryEpisodeService suscribe |
| `StoryCampaignUI_ResponsivePanelSizeCalculation` | CalculateResponsivePanelSize devuelve valores válidos |
| `StoryProgressTracker_ActIndexConversion` | Conversión romanos→índice (reflexión) |
| `StoryProgressTracker_PreviousActLogic` | GetPreviousAct correcto (reflexión) |

---

## Validación de Compilación

```bash
> dotnet build Assembly-CSharp.csproj
Compilación correcta. 0 Advertencia(s) 0 Errores

> dotnet build Assembly-CSharp-Editor.csproj
Compilación correcta. 0 Advertencia(s) 0 Errores
```

---

## Integración con Sistemas Existentes

| Sistema | Punto de Integración |
|---------|---------------------|
| **StoryEpisodeService** | Fuente de definiciones, estados, CanActivate, eventos OnStoryEpisodeActivated/Completed |
| **StoryEpisodeLoader** | Índices por acto/receta para lista agrupada y ordenada (P0>P1>P2, chapter_index) |
| **NotebookService** | GetUnlockedPages() para pestaña Progreso → Cuaderno |
| **RestaurantIdentityEvaluator** | GetIdentity() para pestaña Progreso → Identidad + decoraciones |
| **RecipeManager/RecipeMasteryManager** | Resolución de RecipeSO, maestría para progreso y desbloqueo |
| **QuestManager** | Condiciones "quest:xxx" en gameplay.conditions |
| **ProgressionManager** | Nivel actual para unlock_level |
| **UIFontHelper/UIDesignTheme** | Estilos cozy consistentes con OrderBoardUI/NarrativeBubbleUI |
| **UIScrollHelper** | ScrollRect + RectMask2D automático en contenedores |
| **SafeAreaFitter** | Notch/islas dinámicas iOS/Android |
| **GameEvents** | Suscripción a OnQuestCompleted, OnRecipeMasteryUpgraded, etc. para refresh automático |

---

## Próximos Pasos (Fuera de Alcance)

1. **Prefab de StoryListItem** en `Assets/_Projet/Prefabs/UI/StoryListItem.prefab` para asignar en Inspector
2. **Iconos de pestañas** (sprites tabActive/tabInactive en `Art/UI/Phone/`)
3. **Ilustraciones de cuaderno** (`Art/UI/Notebook/ill_*.png` referenciadas en NotebookPage.illustrationSpritePath)
4. **Contenido Especiales**: Integración real con Radio Local (CustomRadioManager) y Chef Specials
5. **Reseñas**: Sistema de reseñas de clientes para pestaña Progreso
6. **Animaciones de entrada** (DOTween/LeanTween) para transiciones de pestaña más suaves

---

## Notas de Diseño

- **Arquitectura desacoplada**: UI no modifica estado, solo lee de servicios. Acciones (activar historia) via `StoryEpisodeService.Activate()`.
- **Data-driven**: Toda la estructura viene del JSON `Resources/Narrative/historias_40_datos` (40 episodios, 8 actos, prioridades P0/P1/P2).
- **Extensible**: Pestaña "Especiales" preparada para Radio/ChefSpecials sin tocar código base.
- **Performance**: Listas se reconstruyen solo al cambiar pestaña o recibir GameEvents; no hay Update() pesado.
- **Localization-ready**: Textos en español chileno (es-CL), fuentes vectoriales Fredoka/Outfit soportan ñ/acentos.