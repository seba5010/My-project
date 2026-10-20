# Historias de Usuario - VDC-ATR-020: Capítulo 20 - Construcción Mejorada

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 20 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalMueblesColocados, totalColocacionesFallidas, ocupacionGrilla, tamañoGrilla, ch20Unlocked se cargan del save
- [ ] Debug log: "[Chapter20_ConstruccionMejorada] Capítulo 20 inicializado"
- [ ] InicializarOcupacionGrilla() llamado si ocupacionGrilla.Count == 0
- [ ] Verificación de progreso CheckCH20Progress() después de inicializar

## Historia 2: Colocar Mueble
**Título:** Como jugador, puedo colocar un mueble en la grilla  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método ColocarMueble(nombreElemento, posicionGrilla, rotacion) ejecutado
- [ ] string claveGrilla = $"celda_{(int)(posicionGrilla.x * tamañoGrilla + posicionGrilla.y)}" calculada correctamente
- [ ] Verificar si ocupacionGrilla[claveGrilla] ya es true (celda ocupada)
- [ ] Si ocupada: totalColocacionesFallidas++, retornar false, mostrar warning
- [ ] Si libre: marcar ocupacionGrilla[claveGrilla] = true
- [ ] totalMueblesColocados++ después de colocar exitosamente
- [ ] HistorialColocacion creado con elementoID, nombreElemento, posicionGrilla, rotacion, exitoso = true, tiempoColocacion = Time.time
- [ ] historialColocaciones.Add(historial)
- [ ] historialColocaciones limitado a últimos 50 (RemoveAt(0) si > 50)
- [ ] Actualizar save con nuevos valores

## Historia 3: Ocupación de Grilla
**Título:** Como sistema, validación de ocupación en grilla  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ocupacionGrilla es Dictionary<string, bool> con tamaño tamañoGrilla * tamañoGrilla
- [ ] InicializarOcupacionGrilla() crea todas las celdas como false: for i en 0..tamañoGrilla*tamañoGrilla-1, ocupacionGrilla[$"celda_{i}"] = false
- [ ] ColocarMueble verifica claveGrilla antes de colocar
- [ ] Celda ocupada impide colocación y incrementa totalColocacionesFallidas

## Historia 4: Historial de Colocaciones
**Título:** Como jugador, puedo ver el historial de colocaciones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] historialColocaciones mantiene registro de todas las colocaciones
- [ ] Lista limitada a últimos 50 colocaciones (RemoveAt(0) si > 50)
- [ ] Cada entrada tiene: elementoID, nombreElemento, posicionGrilla, rotacion, exitoso, tiempoColocacion
- [ ] Se pueden ver colocaciones pasadas y si fueron exitosas o no

## Historia 5: Desbloqueo del Capítulo 20
**Título:** Como jugador, sé cuándo el Capítulo 20 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch20Unlocked se pone en true cuando totalMueblesColocados >= 15 y !ch20Unlocked
- [ ] save.ch20Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH20", "Construcción Mejorada") se dispara
- [ ] Condición: totalMueblesColocados >= 15 y !ch20Unlocked

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de construcción  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalMueblesColocados = save.totalMueblesColocados ?? 0
- [ ] totalColocacionesFallidas = save.totalColocacionesFallidas ?? 0
- [ ] ocupacionGrilla = save.ocupacionGrilla ?? nuevo Dictionary<string, bool>()
- [ ] historialColocaciones = save.historialColocaciones ?? nuevo List<HistorialColocacion>()
- [ ] ch20Unlocked = save.ch20Unlocked ?? false
- [ ] Todo el estado de construcción se restaura correctamente

## Historia 7: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de Inicialización
**Título:** como sistema, Initialize() configura ocupación de grilla si está vacía  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si ocupacionGrilla.Count == 0, se llama InicializarOcupacionGrilla()
- [ ] Todas las celdas del grid (tamañoGrilla × tamañoGrilla) inicializadas como false
- [ ] Dictionary<string, bool> poblado completamente antes de usarse

## Historia 9: Build y Compilación
**Título:** Como desarrollador, el capítulo 20 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter20_ConstruccionMejorada.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 8: Integración con Economía
**Título:** Como jugador, colocar muebles integra con EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Colocar mueble puede tener costo definido (aunque en este capítulo es principalmente de ocupación)
- [ ] Si se implementa costo, economyManager.AddCoins() llamado después de colocar exitosamente
- [ ] Fondos insuficientes impiden la colocación o muestran advertencia

## Historia 9: Integración con Misiones
**Título:** Como jugador, construcción integra con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones pueden requerir colocar cierto número de muebles exitosamente
- [ ] totalMueblesColocados contribuye al progreso de misión
- [ ] Desbloqueo de misiones depende de muebles colocados

## Historia 10: Validación de Posición
**Título:** Como sistema, validación de posición en grilla  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] posicionGrilla.x y posicionGrilla.y deben estar dentro de límites 0 a tamañoGrilla-1
- [ ] Posición fuera de límites se maneja gracefully (no crash, retorna false)
- [ ] UI muestra advertencia si posición inválida

## Historia 10: Rotación Sostenible
**Título:** Como jugador, la rotación es válida (0, 90, 180, 270)  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] rotacion debe ser 0, 90, 180 o 270
- [ ] Rotación inválida se clampea o maneja gracefully
- [ ] UI muestra orientación correcta según rotación

## Historia 11: Muebles Repetidos
**Título:** Como jugador, se pueden colocar múltiples muebles de mismo tipo  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalMueblesColocados incrementa por cada colocación exitosa en celdas diferentes
- [ ] Cada celda solo puede tener un mueble (occupacionGrilla previene solapamiento)
- [ ] historialColocaciones registra cada colocación por separado

## Historia 12: Fallos de Colocación
**Título:** Como jugador, los fallos de colocación se cuentan  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalColocacionesFallidas incrementa cada vez que falla ColocarMueble
- [ ] Causas: celda ocupada, posición fuera de límites, rotación inválida
- [ ] UI puede mostrar número de fallos para seguimiento

## Historia 13: Tamaño de Grilla
**Título:** Como jugador, el tamaño de grilla es configurable  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] tamañoGrilla es configurable (default: 10, significa grid 10×10 = 100 celdas)
- [ ] Puede ajustarse a 5, 10, 15 o según necesidad del diseño
- [ ] InicializarOcupacionGrilla() adapta tamaño automáticamente

## Historia 14: Elemento Inexistente
**Título:** Como sistema, manejo de elemento inexistente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si nombreElemento está vacío o nulo, manejar gracefully
- [ ] No causar error en la creación del historial
- [ ] Usar nombre por defecto o saltar la colocación

## Historia 15: Integración con Progresión
**Título:** Como jugador, construcción integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalMueblesColocados contribuye al progreso general
- [ ] Desbloqueo de nuevas áreas o funcionalidades depende de muebles colocados
- [ ] No hay conflicto entre construcción y progresión

## Historia 15: Integración con Misiones Avanzadas
**Título:** Como jugador, construcción contribuye a misiones de decoración  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones pueden requerir colocar muebles específicos
- [ ] Progreso de misión de decoración contribuye a misiones generales
- [ ] Recompensas especiales por cumplir objetivos de construcción

## Historia 16: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (verificar eventos que desuscribir si aplica)
- [ ] totalMueblesColocados, totalColocacionesFallidas, ocupacionGrilla limpieza
- [ ] historialColocaciones limpieza
- [ ] Sin memory leaks de datos

## Historia 16: Estado de Celda
**Título:** Como jugador, estado de cada celda se refleja correctamente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Cada celda en ocupacionGrilla es true (ocupada) o false (libre)
- [ ] UI puede consultar estado de cualquier celda (x, y)
- [ ] Estado se guarda y restaura correctamente al cargar juego

## Historia 17: Múltiples Intentos
**Título:** Como jugador, intentos fallidos no afectan progreso positivo  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalColocacionesFallidas cuenta fallos independientemente de éxitos
- [ ] totalMueblesColocados solo incrementa en colocaciones exitosas
- [ ] Ambos contadores son independientes y acumulativos

## Historia 18: Posición Grilla Precisa
**Título:** Como jugador, posición en grilla es precisa  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] posicionGrilla es Vector2 con coordenadas x, y enteras o decimales
- [ ] Cálculo de claveGrilla: $"celda_{(int)(posicionGrilla.x * tamañoGrilla + posicionGrilla.y)}"
- [ ] Conversión a entero manejada correctamente para índice

## Historia 18: Tiempo de Colocación
**Título:** Como jugador, tiempo de colocación se registra  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialColocacion.tiempoColocacion = Time.time al colocar
- [ ] Registra cuándo se colocó cada elemento
- [ ] Puede usarse para estadísticas de velocidad de colocación

## Historia 19: Integración con Economía Avanzada
**Título:** Como jugador, construcción integra completamente con economía  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Colocar muebles consume recursos del EconomyManager
- [ ] Economía balanceada con costo de muebles vs recompensas del juego
- [ ] Sistema consistente con Chapter21_SistemaEconomía CLP format

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 20 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH20Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter20_ConstruccionMejorada.cs