# Historias de Usuario - VDC-ATR-017: Capítulo 17 - Personalización y Decoración

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 17 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalElementosDecoracion, elementosPorCategoria, categoriasDecoracion, historialElementos se cargan del save
- [ ] ch17Unlocked se carga correctamente (false por defecto)
- [ ] Debug log: "[Chapter17_PersonalizacionDecoracion] Capítulo 17 inicializado"
- [ ] CategoriasPorDefecto() llamado si categoriasDecoracion.Count == 0
- [ ] Verificación de progreso CheckCH17Progress() después de inicializar

## Historia 2: Colocar Elemento de Decoración
**Título:** Como jugador, puedo colocar un elemento de decoración  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método ColocarElemento(nombreElemento, categoria, posicion, rotacion) ejecutado
- [ ] Si categoria no existe en elementosPorCategoria, se crea con valor 0
- [ ] totalElementosDecoracion++ después de colocar
- [ ] elementosPorCategoria[categoria]++ después de colocar
- [ ] HistorialElemento creado con elementoID, nombreElemento, categoria, fechaColocacion, posicion, rotacion
- [ ] historialElementos.Add(historial)
- [ ] historialElementos limitado a últimos 50 elementos (remueve el primero si > 50)
- [ ] Actualizar save con nuevos valores

## Historia 3: Categorías por Defecto
**Título:** Como jugador, se inicializan categorías de decoración por defecto  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si categoriasDecoracion.Count == 0, se llama CategoriasPorDefecto()
- [ ] Lista default: ["Mesas", "Sillas", "Iluminación", "Pisos", "Paredes", "Accesorios", "Plantas", "Arte"]
- [ ] Todas las categorías inicializadas vacías en elementosPorCategoria

## Historia 4: Historial de Elementos
**Título:** Como jugador, puedo ver el historial de elementos colocados  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] historialElementos mantiene registro de todos los elementos colocados
- [ ] Lista limitada a últimos 50 elementos (RemoveAt(0) si > 50)
- [ ] Cada entrada tiene: elementoID, nombreElemento, categoria, fechaColocacion, posicion, rotacion
- [ ] Se pueden ver elementos pasados y sus posiciones/rotaciones

## Historia 5: Desbloqueo del Capítulo 17
**Título:** Como jugador, sé cuándo el Capítulo 17 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch17Unlocked se pone en true cuando totalElementosDecoracion >= totalElementosMeta (25)
- [ ] save.ch17Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH17", "Personalización y Decoración") se dispara
- [ ] Condición: totalElementosDecoracion >= totalElementosMeta y !ch17Unlocked

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de decoración  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalElementosDecoracion = save.totalElementosDecoracion ?? 0
- [ ] elementosPorCategoria = save.elementosPorCategoria ?? nuevo Dictionary<string, int>()
- [ ] categoriasDecoracion = save.categoriasDecoracion ?? nuevo List<string>()
- [ ] historialElementos = save.historialElementos ?? nuevo List<HistorialElemento>()
- [ ] ch17Unlocked = save.ch17Unlocked ?? false
- [ ] Todos los valores de decoración se restauran correctamente

## Historia 7: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de Inicialización
**Título:** Como sistema, Initialize() configura categorías por defecto si están vacías  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si categoriasDecoracion.Count == 0, se llama CategoriasPorDefecto()
- [ ] Las 8 categorías por defecto se añaden a la lista
- [ ] elementosPorCategoria dictionary se inicializa con todas las categorías en 0

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (verificar si hay eventos que desuscribir)
- [ ] totalElementosDecoracion, elementosPorCategoria, historialElementos limpieza
- [ ] Sin memory leaks de datos

## Historia 10: Progreso Ponderado CH17
**Título:** Como jugador, el progreso CH17 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en totalElementosDecoracion, elementosPorCategoria, historialElementos
- [ ] Fórmula: elementos colocados (60%) + distribución por categorías (25%) + historial (15%)
- [ ] Consistente con patrón universal de capítulos

## Historia 11: Build y Compilación
**Título:** Como desarrollador, el capítulo 17 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter17_PersonalizacionDecoracion.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Economía
**Título:** Como jugador, colocar elementos de decoración puede tener costo en oro  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Colocar elemento puede descontar cantidad definida de EconomyManager.Coins
- [ ] Costo configurable por tipo de elemento/categoría
- [ ] Si fondos insuficientes, no se coloca y muestra warning

## Historia 13: Integración con Inventario
**Título:** Como jugador, decoración integra con sistema de inventario  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Algunos elementos de decoración requieren ingredientes del inventario
- [ ] Al colocar, se verifican y decrementan los ingredientes necesarios
- [ ] No se puede colocar si faltan ingredientes en inventario

## Historia 14: Validación de Categoría
**Título:** Como sistema, validación de categoría de elemento  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Solo categorías definidas en categoriasDecoracion son aceptadas
- [ ] Categoría inválida se maneja gracefully (ignorar o asignar a "Accesorios" por defecto)
- [ ] UI muestra categorías disponibles para selección

## Historia 14: Historial Límite
**Título:** Como jugador, el historial se mantiene limitado  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialElementos nunca excede los 50 elementos
- [ ] Cuando añade el 51°, se remueve el primero (RemoveAt(0))
- [ ] Los 50 elementos más recientes siempre están disponibles

## Historia 15: Número de Elementos Meta
**Título:** Como jugador, el número total de elementos meta es configurable  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalElementosMeta es configurable (default: 25)
- [ ] Puede ajustarse a 10, 25, 50 o 100 según necesidad
- [ ] El progreso se adapta automáticamente al número meta

## Historia 16: Integración con Misiones
**Título:** Como jugador, decoración integra con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones pueden requerir colocar cierto número de elementos de decoración
- [ ] Progreso de misión contribuye a completado general
- [ ] Desbloqueo de misiones depende de elementos colocados

## Historia 17: Tipo de Elemento
**Título:** Como jugador, los elementos tienen tipos definidos  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Los elementos pueden categorizarse por tipo (mesa, silla, decoración, etc.)
- [ ] La categoría determina el tamaño y posición en grilla
- [ ] UI distingue tipos por icono y color

## Historia 18: Posición y Rotación
**Título:** Como jugador, los elementos se colocan con posición y rotación precisas  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] posicion y rotacion se guardan en HistorialElemento
- [ ] Posición Vector3 y rotación Quaternion se serializan correctamente en save
- [ ] Al cargar, posición y rotación se restauran exactamente

## Historia 19: Elemento Repetido
**Título:** Como jugador, se pueden colocar múltiples elementos de mismo tipo  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalElementosDecoracion incrementa por cada colocación exitosa
- [ ] elementosPorCategoria[categoria] incrementa por cada colocación
- [ ] No hay límite máximo por categoría a menos que se configure
- [ ] Historial registra cada colocación por separado

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 17 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH17Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (60/25/15)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter17_PersonalizacionDecoracion.cs