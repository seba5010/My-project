# Historias de Usuario - VDC-ATR-024: Capítulo 24 - Recetas Completo

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 24 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalRecetasDesbloqueadas, recetasPorCategoria, recetasMetaPorCategoria, historialRecetas, ch24Unlocked se cargan del save
- [ ] Debug log: "[Chapter24_RecetasCompleto] Capítulo 24 inicializado"
- [ ] Si recetasMetaPorCategoria.Count == 0, se inicializan con 5 categorías por defecto: entrada=20, plato_fuerte=40, postre=20, bebida=15, combinado=13
- [ ] Verificación de progreso CheckCH24Progress() después de inicializar

## Historia 2: Desbloquear Receta
**Título:** Como jugador, puedo desbloquear una receta nueva  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método DesbloquearReceta(nombreReceta, categoria, tiempoCoccion, precioVenta, ingredientesRequeridos) ejecutado
- [ ] totalRecetasDesbloqueadas++ después de desbloquear
- [ ] Si categoria no existe en recetasPorCategoria, se añade con count = 0
- [ ] recetasPorCategoria[categoria]++ incrementa contador de categoría
- [ ] DatosReceta creado con: recetaID = "rec_" + totalRecetasDesbloqueadas, nombreReceta, categoria, tiempoCoccion, precioVenta, ingredientesRequeridos, esEstrella = false
- [ ] historialRecetas.Add(receta) añade al historial
- [ ] Si historialRecetas.Count > recetasMetaTotal (108), RemoveAt(0) para limitar
- [ ] Actualizar save: totalRecetasDesbloqueadas, recetasPorCategoria, recetasMetaPorCategoria, ch24Unlocked, historialRecetas
- [ ] CheckCH24Progress() se llama después de desbloquear

## Historia 3: Marcar Receta como Estrella
**Título:** Como jugador, puedo marcar una receta como "Estrella Dorada"  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método MarcarRecetaEstrella(nombreReceta) ejecutado
- [ ] Recorre historialRecetas buscando nombreReceta coincidente
- [ ] Si encuentra: receta.esEstrella = true
- [ ] Si no encuentra: retorna sin error (no hace nada)
- [ ] Actualizar save con esEstrella = true

## Historia 4: Desbloqueo del Capítulo 24
**Título:** Como jugador, sé cuándo el Capítulo 24 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch24Unlocked se pone en true cuando totalRecetasDesbloqueadas >= recetasMetaTotal (108) y !ch24Unlocked
- [ ] save.ch24Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH24", "Recetas Completo") se dispara
- [ ] Condición: totalRecetasDesbloqueadas >= 108 y !ch24Unlocked

## Historia 5: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de recetas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalRecetasDesbloqueadas = save.totalRecetasDesbloqueadas ?? 0
- [ ] recetasPorCategoria = save.recetasPorCategoria ?? nuevo Dictionary<string, int>()
- [ ] recetasMetaPorCategoria = save.recetasMetaPorCategoria ?? nuevo Dictionary<string, int>()
- [ ] ch24Unlocked = save.ch24Unlocked ?? false
- [ ] historialRecetas = save.historialRecetas ?? nuevo List<DatosReceta>()
- [ ] Todo el estado de recetas se restaura correctamente

## Historia 6: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 7: Eventos de Inicialización
**Título:** Como sistema, Initialize() configura categorías meta si están vacías  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si recetasMetaPorCategoria.Count == 0, se inicializan con 5 categorías por defecto
- [ ] Categorías por defecto: entrada=20, plato_fuerte=40, postre=20, bebida=15, combinado=13
- [ ] Suma de categorías por defecto = 108 = recetasMetaTotal

## Historia 8: Build y Compilación
**Título:** Como desarrollador, el capítulo 24 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter24_RecetasCompleto.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 9: Integración con Misiones
**Título:** Como jugador, sistema de recetas integra con misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalRecetasDesbloqueadas contribuye al progreso de misión
- [ ] Algunas misiones pueden requerir recetas específicas o categorías completadas
- [ ] historialRecetas puede ser revisado para objetivos de misión

## Historia 10: Categoría Inexistente
**Título:** Como sistema, validación de categoría de receta inexistente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] DesbloquearReceta con categoría que no está en recetasMetaPorCategoria
- [ ] Aún así, se registra (se añade automáticamente a recetasPorCategoria)
- [ ] No causa error o excepción

## Historia 11: Historial de Recetas Limitado
**Título:** Como jugador, el historial de recetas se mantiene limitado  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialRecetas limitado a últimas 108 recetas (recetasMetaTotal)
- [ ] Si > 108, RemoveAt(0) remueve la más antigua
- [ ] Las 108 más recientes siempre están disponibles

## Historia 12: Tiempo de Cocción
**Título:** Como jugador, el tiempo de cocción se registra por receta  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] tiempoCoccion es un valor entero en segundos
- [ ] Puede variar según complejidad de la receta
- [ ] Historial refleja el tiempo de cada receta

## Historia 13: Precio de Venta
**Título:** Como jugador, el precio de venta se registra por receta  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] precioVenta es un valor entero en CLP
- [ ] Refleja el valor comercial de la receta
- [ ] Historial refleja el precio de cada receta

## Historia 14: Ingredientes Requeridos
**Título:** Como jugador, el número de ingredientes requeridos se registra  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] ingredientesRequeridos es un valor entero
- [ ] Refleja la complejidad de la receta (más ingredientes = más compleja)
- [ ] Historial refleja los ingredientes de cada receta

## Historia 15: Progreso Ponderado CH24
**Título:** Como jugador, el progreso CH24 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Fórmula: recetas desbloqueadas (50%) + distribución por categoría (30%) + historial (20%)
- [ ] currentPoints += Mathf.RoundToInt(50f * totalRecetasDesbloqueadas / recetasMetaTotal) - max 50%
- [ ] currentPoints += Mathf.RoundToInt(30f * totalRecetasCategoria / recetasMetaTotal) - max 30% (suma de todos los valores en recetasPorCategoria)
- [ ] currentPoints += Mathf.RoundToInt(20f * historialRecetas.Count / recetasMetaTotal) - max 20% (a 108 recetas)
- [ ] Mathf.Clamp(currentPoints, 0, 100) asegura rango 0-100
- [ ] Consistente con patrón universal adaptado (50/30/20)

## Historia 15: Progreso por Distribución de Categoría
**Título:** Como jugador, distribución de categorías afecta progreso  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalRecetasCategoria = suma de todos los valores en recetasPorCategoria
- [ ] Si totalRecetasDesbloqueadas = 0, progreso distribución = 0 (evitar división por cero)
- [ ] Distribución equilibrada contribuye más al progreso

## Historia 16: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (verificar eventos que desuscribir si aplica)
- [ ] totalRecetasDesbloqueadas, recetasPorCategoria, historialRecetas limpieza
- [ ] Sin memory leaks de datos de recetas

## Historia 17: Integración con Economía
**Título:** Como jugador, sistema de recetas integra con EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] precioVenta de recetas contribuye a economía total
- [ ] Comprar ingredientes para recetas consume monedas
- [ ] Sistema consistente con Chapter21_SistemaEconomía usando CLP

## Historia 18: Categorías Ajustables
**Título:** Como jugador, las categorías meta son configurables  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] recetasMetaPorCategoria es configurable en Inspector
- [ ] Valores por defecto: entrada=20, plato_fuerte=40, postre=20, bebida=15, combinado=13
- [ ] Suma debe igualar recetasMetaTotal (108)
- [ ] CheckCH24Progress() usa los valores actuales

## Historia 19: Integración con Progresión
**Título:** Como jugador, sistema de recetas integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalRecetasDesbloqueadas contribuye al progreso general
- [ ] Desbloqueo de nuevas recetas depende del nivel del jugador
- [ ] No hay conflicto entre recetas y progresión

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 24 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH24Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (50/30/20)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter24_RecetasCompleto.cs