# Propuesta de Mini-Funciones para Muebles Decorativos - Villa del Chef

## 1. Identificación de Objetos Decorativos (desde `posiciones_cocina.txt`)

| Objeto | Posición | Estado | Notas |
|--------|----------|--------|-------|
| `Prop_SpiceShelf_Low` (Especiero bajo) | y=-10.5, x=-7.45 | **Decorativo** | Sin script asociado visible |
| `Prop_DishCounterBase` (Mesa con vajilla/escurridor base) | y=-10.5, x=3.5 | **Decorativo** | Socket `Socket_escurridor` existe pero `Prop_DishRack` (escurridor) es prop separado |
| `Prop_CartService` (Carrito de servicio) | y=-10.5, x=6.5 | **Decorativo** | Escala 0.18, junto a `DeliveryCounter` |
| `Prop_Plant_Wash` (Planta zona lavado) | y=-6.35, x=-7.5 | **Decorativo** | Esquina fregadero |
| `Prop_Plant_Storage` (Planta zona almacenamiento) | y=-6.35, x=7.5 | **Decorativo** | Esquina opuesta |
| `Prop_Plant_Dispatch` (Planta zona despacho) | y=-10.15, x=7.6 | **Decorativo** | Escala 0.75, cerca salida |
| `Prop_WasteBin` (Papelera) | y=-6.5, x=-3.5 | **Decorativo** | Escala 0.05, junto a procesador |
| `Prop_CookingPot` (Olla decorativa) | y=-10.16, x=-6.28 | **Decorativo** | Sobre hornilla izquierda, sin socket propio |
| `BandejaDespacho` (Bandeja despacho) | y=-10.36, x=5.0 | **POR_VERIFICAR** | Tiene sockets `Socket_bandeja_1/2/3`; `DeliveryCounter` y `ServingVisuals` en misma pos |
| `Socket_repisa_sup/inf` (Repisas) | y=-10.32/-10.6, x=-7.45 | **POR_VERIFICAR** | Soportes vacíos sobre especiero |
| `Socket_cubierta_*` / `Socket_frascos` / `Socket_plato` | Varios | **POR_VERIFICAR** | Sockets de props de preparación (`Prop_Prep_*`) |

> **Scripts existentes relevantes** (`scripts_cocina.txt`): `DeliveryCounter.cs`, `FurnitureSocketHost.cs`, `KitchenSurfaceAnchor.cs`, `Chair.cs`, `Table.cs`. No hay scripts para plantas, papelera, especiero, carrito, olla decorativa ni repisas.

---

## 2. Propuestas de Mini-Funciones (ordenadas por riesgo ascendente)

### 1. **Especiero bajo (`Prop_SpiceShelf_Low`)** — *Riesgo: BAJO*
- **Qué hace**: Click → muestra tooltip 3s con **pista de sustitución** del día (ej: "Hoy: cilantro → perejil en un 30% platos"). Usa `RecipeSubstitutionService`.
- **Qué da**: Info útil para planear *mise en place*; 0 recursos.
- **Por qué no rompe balance**: Solo revela dato que ya existe en sistema; no altera recetas ni tiempos.
- **Implementación**: `MonoBehaviour` en prop + `OnMouseDown` / `IPointerClickHandler`; 1 línea llamando a servicio existente.

### 2. **Plantas esquineras (3× `Prop_Plant_*`)** — *Riesgo: BAJO*
- **Qué hace**: Click → animación sutil (balanceo 1s) + **buff "Aire fresco" 60s**: siguiente plato servido gana +5% propina visual (solo feedback, no dinero real).
- **Qué da**: Sensación cozy; micro-recompensa visual.
- **Por qué no rompe balance**: Buff cosmético, no afecta economía ni paciencia; 1 uso cada 5 min por planta (cooldown interno).
- **Implementación**: Script compartido `CozyPlant.cs`; `Animator` trigger + `Coroutine` cooldown.

### 3. **Papelera (`Prop_WasteBin`)** — *Riesgo: BAJO*
- **Qué hace**: Arrastrar ingrediente/utensilio sobrante (desde mano o mesa prep) → **destruye item** + muestra "¡Orden +1!" (contador visual HUD 2s).
- **Qué da**: Limpieza rápida sin ir a menú; feedback satisfactorio.
- **Por qué no rompe balance**: Solo elimina lo que jugador ya decidió descartar; atajo de UX.
- **Implementación**: `IDropHandler` en papelera + referencia a `KitchenActor.heldItem`; 20 líneas.

### 4. **Carrito de servicio (`Prop_CartService`)** — *Riesgo: BAJO-MEDIO*
- **Qué hace**: Click → **alterna modo "Auto-entrega" 30s**: platos listos en `DeliveryCounter` se marcan visualmente (icono check) y suenan campana suave; no mueve platos.
- **Qué da**: Comodidad QoL para detectar platos listos en rush.
- **Por qué no rompe balance**: Solo feedback visual/sonoro; `DeliveryCounter` ya sabe qué está listo.
- **Implementación**: Referencia a `DeliveryCounter.GetReadyDishes()`; `Coroutine` timer; riesgo medio por sincronización mando/táctil.

### 5. **Mesa con vajilla / Escurridor (`Prop_DishCounterBase` + `Prop_DishRack`)** — *Riesgo: MEDIO*
- **Qué hace**: Click → **ciclo visual 3 estados**: "Secando" (platos mojados), "Listos" (brillo), "Vacío". Estado persiste sesión.
- **Qué da**: Organización visual del flujo lavado→emplatado; cero mecánica dura.
- **Por qué no rompe balance**: Puramente cosmético; no interactúa con `Station_Fregadero` ni `DishInstance`.
- **Implementación**: `Animator` 3 clips + `PlayerPrefs` estado; riesgo medio por persistencia sin save principal.

### 6. **Olla decorativa (`Prop_CookingPot`)** — *Riesgo: MEDIO*
- **Qué hace**: Click → **muestra receta rápida del día** (1 plato aleatorio del menú activo) en burbuja 5s; usa `ProductionContracts.GetActiveMenu()`.
- **Qué da**: Recordatorio suave sin abrir menú.
- **Por qué no rompe balance**: Info ya accesible en pizarra/contratos; solo atajo visual.
- **Implementación**: UI tooltip dinámico; riesgo medio por escalado texto en pixel art.

### 7. **Repisas (`Socket_repisa_sup/inf`)** — *Riesgo: MEDIO-ALTO*
- **Qué hace**: Click en socket vacío → **coloca/quita frasco genérico** (prop `Prop_Prep_IngredientContainers` clonado). Máx 4 frascos. Persiste sesión.
- **Qué da**: Personalización visual; sensación "mi cocina".
- **Por qué no rompe balance**: Solo decoración; `FurnitureSocketHost` ya gestiona sockets.
- **Implementación**: Extender `FurnitureSocketHost` para props persistentes; riesgo alto por edge cases (limpieza, multiplayer futuro).

### 8. **Bandeja despacho (`BandejaDespacho` + sockets)** — *Riesgo: ALTO* (**POR_VERIFICAR**)
- **Qué hace**: Si `DeliveryCounter` no la usa: click → **pre-carga 1 plato listo** (visual) para servir rápido con click derecho.
- **Qué da**: Micro-optimización flujo.
- **Por qué no rompe balance**: Solo 1 plato; `DeliveryCounter` valida entrega real.
- **Riesgo**: Colisión con `DeliveryCounter.cs` y `ServingVisuals`; tocar lógica de despacho = alto.

---

## 3. Recomendación: **Top 4 para implementar ya**

| # | Objeto | Riesgo | Esfuerzo estimado | Valor cozy |
|---|--------|--------|-------------------|------------|
| 1 | **Especiero bajo** | Bajo | 30 min | Pista diaria útil + lore chileno |
| 2 | **Plantas (3)** | Bajo | 45 min (shared) | Vida al espacio, feedback táctil |
| 3 | **Papelera** | Bajo | 30 min | Limpieza satisfactoria, UX real |
| 4 | **Carrito de servicio** | Bajo-Medio | 60 min | QoL rush hour, sonido campana |

**Total**: ~2.5 h dev, 0 riesgo de balance, 100% compatibles PC/táctil/mando, sin halos (click directo en collider 2D existente).