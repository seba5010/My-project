# Historias de Usuario - VDC-ATR-009: Capítulo 09 - Inventory Ingredientes

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 09 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, ingredientesInventario, espacioInventarioMaximo se cargan del save
- [ ] ch09Unlocked se carga correctamente (false por defecto)
- [ ] Dictionary de ingredientes vacío o con valores por defecto
- [ ] Debug log: "[Chapter09_InventoryIngredientes] Capítulo 9 inicializado"
- [ ] Verificación de progreso CheckCH09Progress() después de inicializar

## Historia 2: Agregar Ingrediente a Inventario
**Título:** Como jugador, puedo agregar ingredientes al inventario  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ingredientesInventario[ingredientID]++ cuando se agrega un ingrediente
- [ ] Si ingredientID no existe, se crea con valor 1
- [ ] Si ya existe, se incrementa en 1 (o cantidad especificada)
- [ ] Se verifica condición de desbloqueo CheckCH09Progress()

## Historia 3: Quitar Ingrediente del Inventario
**Título:** Como jugador, puedo quitar ingredientes del inventario  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ingredientesInventario[ingredientID]-- cuando se usa un ingrediente
- [ ] Si cantidad llega a 0, se puede remover la key o mantener en 0
- [ ] Nunca permite cantidad negativa (clampeo a 0)
- [ ] Se verifica condición de desbloqueo CheckCH09Progress()

## Historia 4: Verificar Cantidad de Ingrediente
**Título:** Como jugador, puedo consultar cuántos ingredientes tengo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] ingredientesInventario[ingredientID] retorna cantidad actual
- [ ] Si ingredientID no existe, retorna 0
- [ ] Formato de retorno: entero >= 0

## Historia 5: Espacio Máximo de Inventario
**Título:** Como jugador, hay límite de espacio en el inventario  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] espacioInventarioMaximo define límite total de items
- [ ] total de items = suma de todos ingredientesInventario.values
- [ ] Cuando total >= espacioInventarioMaximo, no se pueden agregar más
- [ ] Debug warning o UI mensaje de inventario lleno

## Historia 7: Desbloqueo del Capítulo 09
**Título:** Como jugador, sé cuándo el Capítulo 09 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch09Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch09Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH09", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH09Progress()

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de inventario  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, ingredientesInventario = save.ingredientesInventario ?? nuevo diccionario vacío
- [ ] espacioInventarioMaximo = save.espacioInventarioMaximo ?? valorDefault
- [ ] ch09Unlocked = save.ch09Unlocked ?? false
- [ ] Todos los ingredientes y cantidades se restauran correctamente

## Historia 7: Dictionary de Ingredientes
**Título:** Como jugador, el dictionary de ingredientes funciona correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] ingredientesInventario = new Dictionary<string, int>() inicializa correctamente
- [ ] Keys son IDs de ingredientes: "choclo", "viena", "palta", "tomate", "pan", etc.
- [ ] Values son cantidades enteras >= 0
- [ ] TryGetValue funciona para obtener cantidad de ingrediente específico

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: Eventos Estáticos
**Título:** Como sistema, GameEvents se suscribe a eventos de inventario  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de inventario en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] ingredientesInventario limpieza
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH09
**Título:** Como jugador, el progreso CH09 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en total de ingredientes, espacio usado, tipos de ingredientes
- [ ] Fórmula ponderada consistente con patrón universal (40% total items + 30% espacio usado + 30% diversidad)

## Historia 10: Ingredientes Críticos
**Título:** Como jugador, ingredientes críticos son prioridad  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] criticalIngredients de capítulo 03 aún aplicándose aquí
- [ ] Estos ingredientes pueden tener bonus o prioridad en el inventario
- [ ] Faltantes de críticos afectan progreso del capítulo 03

## Historia 10: Ingredientes por Tipo
**Título:** Como jugador, agrupo ingredientes por tipo  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Algunos ingredientes son "críticos", otros "opcionales"
- [ ] El sistema distingue entre tipos
- [ ] Afecta recetas y preparación

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 09 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter09_InventoryIngredientes.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Recetas
**Título:** Como jugador, inventario integra con sistema de recetas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tener ingredientes en inventario es requisito para cocinar recetas
- [ ] Cocinar recetas decrementa ingredientesInventario automáticamente
- [ ] No se pueden cocinar si faltan ingredientes

## Historia 13: Validación de IDs
**Título:** Como sistema, validación de IDs de ingredientes  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] ingredientID debe ser string válido
- [ ] IDs vacíos o null se manejan gracefully (retornan 0 o error controlado)
- [ ] Formato consistente de IDs

## Historia 13: Inventario Lleno
**Título:** Como jugador, manejo de inventario lleno  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cuando inventario lleno, intentar agregar más muestra warning
- [ ] No causa crash o error fatal
- [ ] UI muestra mensaje "Inventario Lleno"

## Historia 14: Validación Cruzada
**Título:** Como desarrollador, capítulo 09 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH09Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter09_InventoryIngredientes.cs