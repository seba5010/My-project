# Historias de Usuario - VDC-ATR-001/002: Capítulo 01-02 - Primer Fuego

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 01 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Los campos campaignContract, suppliersVisited, ingredientsInStock, ordersCompletedWithIngredients se cargan del save
- [ ] ch01Unlocked se carga correctamente (false por defecto)
- [ ] criticalIngredients se inicializa con: ["choclo", "viena", "palta", "tomate", "pan"]
- [ ] ingredientStockLevels se inicializa con stock por defecto (10 por cada ingrediente)
- [ ] Se registran eventos: OnIngredientPurchased, OnOrderCompleted, OnInventoryChanged
- [ ] Debug log: "[Chapter01_02_PrimerFuego] Capítulo 01 inicializado"
- [ ] Verificación de progreso después de inicializar

## Historia 2: Comprar Ingredientes
**Título:** Como jugador, puedo comprar ingredientes y actualizar stock  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Evento OnIngredientPurchased(string ingredientID, int amount) se dispara correctamente
- [ ] Si ingredientID está en criticalIngredients, se actualiza ingredientStockLevels[ingredientID] += amount
- [ ] suppliersVisited se actualiza a máximo de GetSupplierForIngredient(ingredientID)
- [ ] Se verifica condición de desbloqueo CheckCH01Progress() después de comprar
- [ ] Stock inicial: 10 de cada ingrediente crítico
- [ ] Formato de stock actualizado en logs

## Historia 3: Completar Pedidos con Ingredientes
**Título:** Como jugador, puedo completar pedidos cuando hay ingredientes disponibles  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Evento OnOrderCompleted() se dispara cuando un pedido termina
- [ ] Si hay ingredientes en inventario, ordersCompletedWithIngredients++
- [ ] Se verifica condición de desbloqueo CH01 después de completar pedido
- [ ] Formato de log: progreso actualizado

## Historia 4: Desbloqueo del Capítulo 01
**Título:** Como jugador, sé cuándo el Capítulo 01 se desbloquea  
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
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en suppliersVisited, ingredientsInStock, ordersCompletedWithIngredients
- [ ] Fórmula ponderada consistente con patrón universal

## Historia 12: Inicialización Sin Save Manager
**Título:** Como sistema, Initialize() maneja ausencia de SaveManager  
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
- [ ] currentHelperSkills es del enum HelperSkills: None, Cooking, Serving, Cleaning, All
- [ ] Se puede establecer en Inspector o mediante código
- [ ] None = sin habilidades, All = todas las habilidades

## Historia 18: Verificación de Proveedor
**Título:** Como sistema, GetSupplierForIngredient() funciona  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método existe que recibe ingredientID
- [ ] Retorna un número entero (índice o ID de proveedor)
- [ ] suppliersVisited = Mathf.Max(suppliersVisited, GetSupplierForIngredient(ingredientID))

## Historia 19: Ingredientes Críticos Fijos
**Título:** Como jugador, los 5 ingredientes críticos son fijos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] criticalIngredients = ["choclo", "viena", "palta", "tomate", "pan"] es constante
- [ ] Estos 5 ingredientes siempre son los mismos en todo el juego
- [ ] Cualquier ingrediente adicional no crítico se maneja aparte

## Historia 20: Build y Compilación
**Título:** Como desarrollador, el capítulo 01 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter01_02_PrimerFuego.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa a escena siguiente

---
*Historias generadas con verificación de lógica existente en Chapter01_02_PrimerFuego.cs*