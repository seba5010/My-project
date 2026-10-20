# Historias de Usuario - VDC-ATR-001/002: Capítulo 01-02 - Primer Fuego
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 01 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- ✅ Los campos `ch01ServicesServed`, `ch01CoinsEarned`, `ch02RecipesCooked`, `ch02ClientsServed` se cargan del save
- ✅ `ch01Completed` se carga correctamente (false por defecto)
- ✅ `ch02Unlocked` se carga correctamente (false por defecto)
- ✅ Se registran eventos: `OnCustomerServed`, `OnRecipeCooked`
- ✅ Debug log: `"[Chapter01_02_PrimerFuego] Capítulos 1 y 2 inicializados"`

## Historia 2: Primer Cliente Servido (CH01)
**Título:** Como jugador, sirvo mi primer cliente y completo el Capítulo 01  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnCustomerServed(CustomerSO)` se dispara al servir un cliente
- ✅ Si `!ch01Completed`, `ch01ServicesServed++`
- ✅ `CheckCH01Progress()` se llama después de cada cliente servido
- ✅ Cuando `ch01ServicesServed >= 1` y `!ch01Completed` → `ch01Completed = true`
- ✅ `save.ch01Completed = true` y `save.ch01ServicesServed` se guardan

## Historia 3: Desbloqueo del Capítulo 02
**Título:** Como jugador, el Capítulo 02 se desbloquea automáticamente al completar el 01  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `UnlockCH02()` se llama desde `CheckCH01Progress()` al completar CH01
- ✅ `ch02Unlocked = true` se asigna
- ✅ `ch02RecipesCooked` y `ch02ClientsServed` se resetean a 0
- ✅ `save.ch02Unlocked = true` se guarda
- ✅ Debug log: `"[Chapter01_02_PrimerFuego] CH02 desbloqueado automáticamente después de CH01"`

## Historia 4: Primera Receta Cocinada (CH02)
**Título:** Como jugador, cocino mi primera receta y avanzo el Capítulo 02  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch01Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch01Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH01", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH01Progress()

## Historia 5: Formateo y Logs
**Título:** Como jugador, veo logs apropiados en cada acción  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Logs de inicialización: "[Chapter01_02_PrimerFuego] Capítulo 01 inicializado"
- [ ] Logs de compra: actualización de stock
- [ ] Logs de pedido completado: progreso actualizado
- [ ] Sin errors de NullReferenceException en flujo normal

## Historia 6: Caso Borde - Ingrediente No Crítico
**Título:** Como jugador, qué pasa si compro un ingrediente que no es crítico  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si ingredientID NO está en criticalIngredients, aún se actualiza ingredientStockLevels
- [ ] Pero no se agrega a suppliersVisited automáticamente (usa GetSupplierForIngredient que puede retornar 0)
- [ ] El sistema no rompe, maneja gracefully

## Historia 7: Caso Borde - Stock Lleno
**Título:** Como jugador, qué pasa si compro ingredientes cuando el stock ya es máximo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] ingredientStockLevels[ingredientID] += amount funciona aunque el stock ya sea alto
- [ ] No hay clampeo automático a un máximo en el código actual
- [ ] El sistema permite stock ilimitado (o el máximo lo define otra parte)

## Historia 8: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado económico y de ingredientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, suppliersVisited = save.suppliersVisited ?? 0
- [ ] ingredientsInStock = save.ingredientsInStock ?? 0
- [ ] ordersCompletedWithIngredients = save.ordersCompletedWithIngredients ?? 0
- [ ] ch01Unlocked = save.ch01Unlocked ?? false
- [ ] ingredientStockLevels se restaura desde save.ingredientStockLevels o valores por defecto

## Historia 9: Registros de Ayudantes
**Título:** Como jugador, llevo la historia de ayudantes contratados  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] helperHistory lista se mantiene correctamente
- [ ] Cada ayudante contratado se agrega al historial
- [ ] Límite de historial no especificado en capítulo 01 (puede ser ilimitado)

## Historia 10: Tipos de Personalidad Iniciales
**Título:** Como jugador, los tipos de personalidad se inicializan correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] tiposPersonalidad no está vacío después de Initialize()
- [ ] Si save.tiposPersonalidad es null, se inicializa con lista por defecto
- [ ] Los 5 tipos por defecto: Impaciente, Normal, Exigente, VIP, Frecuente

## Historia 11: Progreso Ponderado CH01
**Título:** Como jugador, el progreso CH01 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `ChapterUnlockedEvents` clase estática existe con `Trigger(string, string)`
- ✅ `OnChapterUnlocked` evento estático `Action<string, string>`
- ✅ `Trigger("CH02", "Primer Fuego")` invoca el evento correctamente

## Historia 7: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada restaura el progreso de CH01 y CH02  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si SaveManager.Instance es null, no causa crash
- [ ] Los valores toman valores por defecto (0 para int, false para bool, listas vacías)
- [ ] Debug warning pero ejecución continúa

## Historia 13: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 14: Dictionary de Stock por Ingrediente
**Título:** Como jugador, el diccionario de stock por ingrediente funciona  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] ingredientStockLevels = new Dictionary<string, int>() funciona
- [ ] Keys son los IDs de ingredientes: "choclo", "vieneza", "palta", "tomate", "pan"
- [ ] Values son cantidades enteras (inicialmente 10)
- [ ] TryGetValue funciona correctamente

## Historia 15: Eventos Estáticos GameEvents
**Título:** Como sistema, GameEvents se suscribe y publica correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] OnIngredientPurchased se dispara al comprar ingredientes
- [ ] OnOrderCompleted se dispara al completar pedidos
- [ ] OnInventoryChanged se dispara al cambiar inventario
- [ ] No hay suscripciones duplicadas en Initialize() múltiple

## Historia 16: Helper Contractado
**Título:** Como jugador, puedo rastrear si hay helper contratado  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] helperContractado field se actualiza correctamente
- [ ] currentHelper se asigna cuando se contrata un helper
- [ ] helperOrdersServed y helperServiceTime rastrean el servicio del helper

## Historia 17: Límite de Historial
**Título:** Como jugador, el historial de ayudantes tiene límite  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] helperHistory.Add() funciona
- [ ] No hay límite especificado en capítulo 01 (diferente a capítulo 22 que limita a 100)

## Historia 17: Habilidades del Helper
**Título:** Como jugador, las habilidades del helper se rastrean  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `GameEvents.OnCustomerServed -= OnCustomerServed`
- ✅ `OnDestroy()` desuscribe `GameEvents.OnRecipeCooked -= OnRecipeCooked`
- ✅ Sin memory leaks de eventos

## Historia 10: CampaignContract Asignable
**Título:** Como desarrollador, campaignContract puede asignarse en el Inspector  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método existe que recibe ingredientID
- [ ] Retorna un número entero (índice o ID de proveedor)
- [ ] suppliersVisited = Mathf.Max(suppliersVisited, GetSupplierForIngredient(ingredientID))

## Historia 11: Ingredientes Críticos
**Título:** Como jugador, los ingredientes críticos están definidos correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ⬜ `criticalIngredients` lista fija — **pertenece al CH03** (IngredienteFaltante), no a CH01
- ⬜ `ingredientStockLevels` Dictionary — **pertenece al CH03**, no a CH01

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 01-02 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación C# sin errores en `Chapter01_02_PrimerFuego.cs`
- ✅ No hay referencias faltantes a namespaces `VillaDelChef.*`
- ✅ `ChapterUnlockedEvents` declarado dentro del mismo archivo correctamente

---
*Verificado contra código fuente real de `Chapter01_02_PrimerFuego.cs`*