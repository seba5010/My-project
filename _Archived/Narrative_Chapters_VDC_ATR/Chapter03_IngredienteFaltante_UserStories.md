# Historias de Usuario - VDC-ATR-003: Capítulo 03 - Ingrediente Faltante
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 03 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `suppliersVisited = save.suppliersVisited ?? 0`
- ✅ `ingredientsInStock = save.ingredientsInStock ?? 0`
- ✅ `ordersCompletedWithIngredients = save.ordersCompletedWithIngredients ?? 0`
- ✅ `ch03Unlocked = save.ch03Unlocked ?? false`
- ✅ `ingredientStockLevels` se restaura desde save o inicializa con 10 por ingrediente crítico
- ✅ Suscripción a: `OnIngredientPurchased`, `OnOrderCompleted`, `OnInventoryChanged`
- ✅ Debug log: `"[Chapter03_IngredienteFaltante] Capítulo 3 inicializado"`

## Historia 2: Ingredientes Críticos Fijos
**Título:** Como jugador, los 5 ingredientes críticos están definidos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `criticalIngredients = ["choclo", "viena", "palta", "tomate", "pan"]`
- ✅ Lista inicializada como `new List<string>` con valores por defecto
- ✅ Cualquier ingrediente fuera de esta lista se maneja sin crash

## Historia 3: Comprar Ingredientes
**Título:** Como jugador, puedo comprar ingredientes y actualizar el stock  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnIngredientPurchased(string ingredientID, int amount)` se ejecuta
- ✅ Si `ingredientStockLevels.ContainsKey(ingredientID)` → `ingredientStockLevels[ingredientID] += amount`
- ✅ `suppliersVisited = Mathf.Max(suppliersVisited, GetSupplierForIngredient(ingredientID))`
- ✅ `CheckCH03Progress()` se llama tras la compra

## Historia 4: Completar Pedidos con Ingredientes
**Título:** Como jugador, completar pedidos verifica si hay ingredientes disponibles  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnOrderCompleted(CustomerSO, RecipeSO)` se ejecuta
- ✅ `CheckIngredientsForRecipe(recipe)` verifica stock por ingrediente requerido
- ✅ Si hay suficientes → `ordersCompletedWithIngredients++`
- ✅ `CheckCH03Progress()` se llama tras el pedido

## Historia 5: Verificación de Ingredientes para Receta
**Título:** Como sistema, CheckIngredientsForRecipe verifica correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Recorre `recipe.requiredIngredients` uno a uno
- ✅ Si `ingredientStockLevels[name] < req.amount` → retorna `false`
- ✅ Si ingrediente no está en el diccionario → retorna `false`
- ✅ Si todos los ingredientes tienen stock suficiente → retorna `true`
- ✅ Si `recipe == null` o `recipe.requiredIngredients == null` → retorna `false`

## Historia 6: Cambios de Inventario
**Título:** Como sistema, los cambios de inventario actualizan el stock del capítulo  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnInventoryChanged(Dictionary<string, int> changes)` se ejecuta
- ✅ Actualiza `ingredientStockLevels[key] = value` para cada cambio registrado
- ✅ `CheckCH03Progress()` se llama tras el cambio

## Historia 7: Desbloqueo del Capítulo 03
**Título:** Como jugador, sé cuándo el Capítulo 03 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH03Progress()` evalúa `CountUniqueSuppliers() >= 3`
- ✅ Si condición se cumple y `!ch03Unlocked` → `ch03Unlocked = true`
- ✅ `save.ch03Unlocked = true` se guarda
- ✅ `save.suppliersVisited` y `save.ordersCompletedWithIngredients` se guardan
- ✅ `ChapterUnlockedEvents.Trigger("CH03", "Ingrediente Faltante")` se dispara
- ✅ Debug log: `"[Chapter03_IngredienteFaltante] CH03 desbloqueado: 3 proveedores visitados"`

## Historia 8: Conteo de Proveedores Únicos
**Título:** Como sistema, los proveedores únicos se cuentan correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CountUniqueSuppliers()` usa `HashSet<string>` para evitar duplicados
- ✅ `GetSupplierFromIngredientKey(key)` extrae prefijo antes del `_`
- ✅ Si el key no tiene `_`, retorna `""` (no cuenta como proveedor)

## Historia 9: Mapeo de Proveedores por Ingrediente
**Título:** Como sistema, GetSupplierForIngredient mapea correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ Si `ingredientID.Contains("elena_")` → retorna `"Elena"`
- ✅ Si `ingredientID.Contains("bruno_")` → retorna `"Bruno"`
- ✅ Si `ingredientID.Contains("market_")` → retorna `"Mercado"`
- ✅ Si no hay match → retorna `"Desconocido"`

## Historia 10: Progreso Ponderado CH03
**Título:** Como jugador, el progreso CH03 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor 0-100
- ✅ 30% por proveedores únicos (max a 3 proveedores)
- ✅ 30% por ingredientes en stock > 0 (max a 5 ingredientes)
- ✅ 40% por pedidos completados con ingredientes (max a 10 pedidos)
- ✅ `Mathf.Clamp(currentPoints, 0, 100)` aplicado

## Historia 11: Desbloqueo Manual
**Título:** Como desarrollador, puedo desbloquear CH03 manualmente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `UnlockCH03()` método público disponible
- ✅ `ch03Unlocked = true` y save actualizado
- ✅ `IsUnlocked()` shorthand disponible como propiedad

## Historia 12: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada restaura el stock de ingredientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `save.ingredientStockLevels != null` → `ingredientStockLevels = new Dictionary<string,int>(save.ingredientStockLevels)`
- ✅ Si `save.ingredientStockLevels == null` → inicializa con 10 por ingrediente crítico
- ✅ Sin crash si SaveManager es null (operador `?.`)

## Historia 13: Limpieza de Eventos
**Título:** Como sistema, los eventos se desuscriben en OnDestroy  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `OnIngredientPurchased`, `OnOrderCompleted`, `OnInventoryChanged`
- ✅ Sin memory leaks de eventos
- ✅ `Chapter03Events` estático con `TriggerCH03Unlocked()` disponible

## Historia 14: Build y Compilación
**Título:** Como desarrollador, el capítulo 03 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación C# sin errores en `Chapter03_IngredienteFaltante.cs`
- ✅ No hay referencias faltantes a namespaces `VillaDelChef.*`
- ✅ `Chapter03Events` declarado correctamente dentro del namespace

---
*Verificado contra código fuente real de `Chapter03_IngredienteFaltante.cs`*