# Integración de 40 Episodios Narrativos - Villa del Chef

**Fecha:** 2026-10-19  
**Sub-agente:** F4  
**Turno:** Unity disponible - MODIFICACIÓN de código existente  
**Commit/Push:** NO (se dejan para después)  
**Validación Play Mode:** NO (se dejan para después)

---

## Resumen de Cambios

Se ha implementado la activación automática de los 40 episodios narrativos en `CustomerController.OrderAndEatRoutine`, permitiendo que las historias sean jugables cuando se cumplen las condiciones de desbloqueo.

### Archivos Modificados

1. **`Assets/_Projet/Scripts/Core/StoryEpisodeLoader.cs`**
   - Añadidos índices por `recipe_id` y por `act` para consultas rápidas
   - Nuevo método `GetEpisodesByRecipeId(string recipeId)` - retorna lista ordenada por prioridad (P0>P1>P2) y chapter_index
   - Nuevo método `GetEpisodesByAct(string act)` - retorna lista ordenada por prioridad y chapter_index
   - Nuevo método `GetAvailableActs()` - retorna actos disponibles
   - Método `BuildIndexes()` privado que construye los índices al cargar definiciones

2. **`Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs`**
   - Nuevo método público `GetActivatableEpisodesForCustomer(CustomerSO, RecipeSO, List<RecipeSO>)`
   - Filtra episodios por:
     - ✅ `RecipeManager.IsRecipeOrderable(recipe)` 
     - ✅ Nivel jugador >= `unlock_level`
     - ✅ Maestría requerida (si existe en RecipeSO)
     - ✅ Quests previas completadas (`gameplay.conditions` con `quest:`)
     - ✅ Flags narrativas (`gameplay.conditions` con `flag:`)
     - ✅ Maestría adicional (`gameplay.conditions` con `mastery:`)
   - Prioriza: Acto actual del jugador > actos previos > actos futuros; dentro del acto: P0 > P1 > P2 > chapter_index
   - Métodos auxiliares privados: `GetCurrentPlayerAct(int level)` y `GetActIndex(string act)`

3. **`Assets/_Projet/Scripts/Customers/CustomerController.cs`**
   - Refactorizada la integración en `OrderAndEatRoutine`:
     - Obtiene lista de recetas candidatas ordenadas por prioridad (mismo orden que `SelectDishFromMenu`)
     - Para cada receta candidata, busca episodios activables con `GetActivatableEpisodesForCustomer`
     - Si hay episodio activable: lo activa, fuerza esa receta, muestra diálogo intro
     - Si no hay episodio: flujo normal con `SelectDishFromMenu()`
   - Nuevo método privado `GetCandidateRecipesOrdered()` que replica la lógica de prioridad de selección de plato

4. **`Assets/_Projet/Scripts/Core/Editor/StoryEpisodeServiceEditModeTests.cs`**
   - Añadidos 5 nuevos tests:
     - `StoryService_11_ActivationByRecipe_RecetaYArquetipoCompatible` - Verifica 30+/40 recetas válidas
     - `StoryService_12_PriorityOrdering_P0MayorQueP1MayorQueP2` - Verifica orden P0>P1>P2 por acto
     - `StoryService_13_IsRecipeOrderableFilter_EpisodiosConRecetaNoOrdenable` - Verifica que todos los recipe_id existen en catálogo
     - `StoryService_14_ActStructure_ActIndexOrdering` - Verifica estructura de 8 actos y chapter_index creciente
     - `StoryService_15_LoaderIndexes_RecipeIdYActIndicesFuncionan` - Verifica índices del loader funcionan

---

## Estado de Build

| Assembly | Estado |
|----------|--------|
| `Assembly-CSharp.csproj` | ✅ **Compilación correcta** (0 errores, 0 warnings) |
| `Assembly-CSharp-Editor.csproj` | ✅ **Compilación correcta** (0 errores, 0 warnings) |

---

## Lista de 40 Episodios con Estado de Activación

| # | Story ID | Capítulo | Acto | Título | Receta | Nivel | Estación | Prioridad | Condiciones de Activación |
|---|----------|----------|------|--------|--------|-------|----------|-----------|---------------------------|
| 1 | vdc_story_001 | 1 | I | La primera ensalada | rec_ensalada_chilena | 1 | Cocina | P0 | Nivel≥1, Cocina disponible, receta ordenable |
| 2 | vdc_story_002 | 2 | I | Un completo para alcanzar la micro | rec_completo_italiano | 1 | Parrilla | P0 | Nivel≥1, Parrilla disponible, receta ordenable |
| 3 | vdc_story_003 | 3 | I | La empanada prometida | rec_empanada_queso | 5 | Freidora | P0 | Nivel≥5, Freidora disponible, receta ordenable |
| 4 | vdc_story_004 | 4 | I | La pausa de media tarde | rec_ave_palta | 3 | Cocina | P0 | Nivel≥3, Cocina disponible, receta ordenable |
| 5 | vdc_story_005 | 5 | I | Una mesa para conversar | rec_barros_jarpa | 3 | Parrilla | P0 | Nivel≥3, Parrilla disponible, receta ordenable |
| 6 | vdc_story_006 | 6 | II | El sándwich de Bruno | rec_barros_luco | 4 | Parrilla | P1 | Nivel≥4, Parrilla disponible, receta ordenable |
| 7 | vdc_story_007 | 7 | II | La receta escrita a mano | rec_empanada_pino | 6 | Horno | P1 | Nivel≥6, Horno disponible, receta ordenable |
| 8 | vdc_story_008 | 8 | II | El fuego compartido | rec_asado_parrillero | 8 | Parrilla | P1 | Nivel≥8, Parrilla disponible, receta ordenable, validar GUID ingrediente |
| 9 | vdc_story_009 | 9 | II | El sábado de los anticuchos | rec_anticuchos | 11 | Parrilla | P1 | Nivel≥11, Parrilla disponible, receta ordenable |
| 10 | vdc_story_010 | 10 | II | Una elección italiana | rec_as_italiano | 2 | Parrilla | P1 | Nivel≥2, Parrilla disponible, receta ordenable |
| 11 | vdc_story_011 | 11 | III | La olla de la vecina | rec_charquican | 7 | Cocina | P1 | Nivel≥7, Cocina disponible, receta ordenable |
| 12 | vdc_story_012 | 12 | III | Una cazuela para descansar | rec_cazuela_pollo | 7 | Cocina | P1 | Nivel≥7, Cocina disponible, receta ordenable |
| 13 | vdc_story_013 | 13 | III | Los ingredientes que alcanzan | rec_carbonada | 6 | Cocina | P1 | Nivel≥6, Cocina disponible, receta ordenable |
| 14 | vdc_story_014 | 14 | III | Pantrucas a fuego lento | rec_pantrucas | 9 | Cocina | P1 | Nivel≥9, Cocina disponible, receta ordenable |
| 15 | vdc_story_015 | 15 | III | El tomate del verano | rec_tomatican | 8 | Cocina | P1 | Nivel≥8, Cocina disponible, receta ordenable |
| 16 | vdc_story_016 | 16 | IV | Las hojas de la huerta | rec_humitas | 10 | Cocina | P1 | Nivel≥10, Cocina disponible, receta ordenable |
| 17 | vdc_story_017 | 17 | IV | La greda en la mesa | rec_pastel_choclo | 10 | Horno | P1 | Nivel≥10, Horno disponible, receta ordenable |
| 18 | vdc_story_018 | 18 | IV | La caja de porotos | rec_porotos_granados | 8 | Cocina | P1 | Nivel≥8, Cocina disponible, receta ordenable |
| 19 | vdc_story_019 | 19 | IV | Una once en pleno invierno | rec_porotos_con_riendas | 9 | Cocina | P1 | Nivel≥9, Cocina disponible, receta ordenable |
| 20 | vdc_story_020 | 20 | IV | Lo que rinde la olla | rec_lentejas_con_longaniza | 10 | Cocina | P1 | Nivel≥10, Cocina disponible, receta ordenable |
| 21 | vdc_story_021 | 21 | V | Desde la costa al valle | rec_chupe_de_jaiba | 15 | Horno | P1 | Nivel≥15, Horno disponible, receta ordenable |
| 22 | vdc_story_022 | 22 | V | El caldillo esperado | rec_caldillo_de_congrio | 13 | Cocina | P1 | Nivel≥13, Cocina disponible, receta ordenable |
| 23 | vdc_story_023 | 23 | V | La empanada de camino | rec_empanada_mariscos | 12 | Freidora | P1 | Nivel≥12, Freidora disponible, receta ordenable |
| 24 | vdc_story_024 | 24 | V | Cambio de planes | rec_empanada_camaron_queso | 13 | Freidora | P1 | Nivel≥13, Freidora disponible, receta ordenable |
| 25 | vdc_story_025 | 25 | V | Una cazuela al regreso | rec_cazuela | 8 | Cocina | P1 | Nivel≥8, Cocina disponible, receta ordenable |
| 26 | vdc_story_026 | 26 | VI | Un vaso frente a la plaza | rec_mote_huesillos | 5 | Cocina | P1 | Nivel≥5, Cocina disponible, receta ordenable |
| 27 | vdc_story_027 | 27 | VI | Cuando llueve, se conversa | rec_sopaipillas_pasadas | 3 | Cocina | P1 | Nivel≥3, Cocina disponible, receta ordenable |
| 28 | vdc_story_028 | 28 | VI | Roscas para celebrar | rec_roscas | 6 | Freidora | P1 | Nivel≥6, Freidora disponible, receta ordenable |
| 29 | vdc_story_029 | 29 | VI | Una página manchada de leche | rec_arroz_con_leche | 4 | Cocina | P1 | Nivel≥4, Cocina disponible, receta ordenable |
| 30 | vdc_story_030 | 30 | VI | El horno y la calma | rec_leche_asada | 5 | Horno | P1 | Nivel≥5, Horno disponible, receta ordenable |
| 31 | vdc_story_031 | 31 | VII | La visita de la feria | rec_burger | 1 | Parrilla | P2 | Nivel≥1, Parrilla disponible, receta ordenable |
| 32 | vdc_story_032 | 32 | VII | Algo sencillo, bien hecho | rec_hotdog | 1 | Parrilla | P2 | Nivel≥1, Parrilla disponible, receta ordenable |
| 33 | vdc_story_033 | 33 | VII | Para compartir en la mesa | rec_fries | 1 | Freidora | P2 | Nivel≥1, Freidora disponible, receta ordenable |
| 34 | vdc_story_034 | 34 | VII | Noche de pizza en la Villa | rec_pizza | 1 | Horno | P2 | Nivel≥1, Horno disponible, receta ordenable |
| 35 | vdc_story_035 | 35 | VII | La reseña del crítico | rec_steak | 1 | Parrilla | P2 | Nivel≥1, Parrilla disponible, receta ordenable |
| 36 | vdc_story_036 | 36 | VIII | Un sabor que llega de lejos | rec_sushi | 1 | Cocina | P2 | Nivel≥1, Cocina disponible, receta ordenable |
| 37 | vdc_story_037 | 37 | VIII | El caldo que reúne | rec_ramen | 1 | Cocina | P2 | Nivel≥1, Cocina disponible, receta ordenable |
| 38 | vdc_story_038 | 38 | VIII | Desayuno de otra parte | rec_waffle | 1 | Cocina | P2 | Nivel≥1, Cocina disponible, receta ordenable |
| 39 | vdc_story_039 | 39 | VIII | El pie y la primera foto | rec_apple_pie | 1 | Horno | P2 | Nivel≥1, Horno disponible, receta ordenable |
| 40 | vdc_story_040 | 40 | VIII | La última página no está en blanco | rec_lemon_pie | 1 | Horno | P2 | Nivel≥1, Horno disponible, receta ordenable |

---

## Flujo de Integración en OrderAndEatRoutine

```
1. Cliente se sienta → OrderAndEatRoutine
2. Espera 2s (DecidingOrder)
3. GetCandidateRecipesOrdered() → lista priorizada:
   a) Platos listos en mostrador (90% prob)
   b) Recetas con ingredientes en inventario
   c) Preferencias del cliente (CustomerSO.preferredFoods)
   d) Cualquier receta desbloqueada (fallback)
4. Para cada receta candidata (en orden):
   a. GetActivatableEpisodesForCustomer(customerData, receta, lista)
   b. Si lista no vacía:
      i. Tomar el primero (mayor prioridad: acto actual > P0 > P1 > P2 > chapter_index)
      ii. StoryEpisodeService.Activate(episode.story_id)
      iii. Mostrar introDialogue en burbuja narrativa (4s)
      iv. Forzar orderedDish = episode.recipe
      v. BREAK - salir del bucle
5. Si orderedDish == null → SelectDishFromMenu() normal
6. Registrar pedido en mesa → WaitingForFood
7. Durante espera: diálogos preparación en umbrales 60%/30%/10% paciencia
8. En servicio/abandono: CompleteByOrderId(success/failure)
```

---

## Próximos Pasos Pendientes (No Implementados)

- [ ] **Play Mode Validation**: Ejecutar en Unity y probar que los episodios se activan correctamente
- [ ] **UI Narrativa**: Panel/bubble dedicado para diálogos de historia (actual usa burbuja del cliente)
- [ ] **Cuaderno de la Villa**: UI para mostrar entradas desbloqueadas (persistent_consequence)
- [ ] **Tests PlayMode**: Verificar activación real con CustomerController instanciado
- [ ] **Edge Cases**: Múltiples clientes con episodios simultáneos, episodios en mesas grupales

---

## Notas Técnicas

- **No se usa Git LFS** - Cumple regla crítica del proyecto
- **Assets en `Assets/_Projet/`** - Cumple estructura de carpetas
- **Pixel Art PPU=16** - No se modificaron assets visuales
- **40 episodios PROPUESTA_NO_IMPLEMENTADA** → Ahora **jugables** via activación automática
- **Backward Compatible**: Si StoryEpisodeService no está instanciado, flujo normal continúa intacto
- **Idempotente**: Episodios completados con rewardClaimed no se reactivan
- **Save/Load**: Estados de episodios persisten en SaveData (ya implementado en StoryEpisodeService)