# Historias de Usuario - VDC-ATR-015: Capítulo 15 - Sistema Eventos Estacionales

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 15 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, estacionActual, eventosEstacionalesActivados, historialEventos se cargan del save
- [ ] ch15Unlocked se carga correctamente (false por defecto)
- [ ] Debug log: "[Chapter15_EventosEstacionales] Capítulo 15 inicializado"
- [ ] Suscripción a GameEvents.OnGameTimeChanged en Initialize()
- [ ] Verificación de progreso CheckCH15Progress() después de inicializar

## Historia 2: Cambio de Estación
**Título:** Como jugador, el tiempo del juego cambia de estación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GameEvents.OnGameTimeChanged se dispara cuando cambia la estación
- [ ] estacionActual se actualiza a la nueva estación
- [ ] ActivarEventosEstacionales() se llama automáticamente
- [ ] Se activan eventos específicos por estación (Festival de Flores/Verano/Cosecha/Invierno)
- [ ] CheckCH15Progress() se verifica después del cambio

## Historia 3: Activar Evento Estacional
**Título:** Como jugador, se activan eventos según la estación actual  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] switch(estacionActual) maneja las 4 estaciones: Primavera, Verano, Otoño, Invierno
- [ ] Cada estación activa su evento correspondiente con nombre y recompensa de oro
- [ ] Festival de Flores (Primavera): evento "Festival de Flores", recompensa 100 CLP
- [ ] Fiesta de Mediodía (Verano): evento "Fiesta de Mediodía", recompensa 150 CLP
- [ ] Cosecha de Otoño (Otoño): evento "Cosecha de Otoño", recompensa 200 CLP
- [ ] Festival de Invierno (Invierno): evento "Festival de Invierno", recompensa 250 CLP

## Historia 4: Historial de Eventos
**Título:** Como jugador, puedo ver el historial de eventos activados  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] historialEventos mantiene registro de todos los eventos activados
- [ ] Lista limitada a últimos 20 eventos (remueve el más antiguo si excede)
- [ ] Cada entrada tiene: fechaActivacion, estacion, eventoNombre, completado, recompensaOro
- [ ] Se pueden ver eventos pasados y sus recompensas

## Historia 5: Desbloqueo del Capítulo 15
**Título:** Como jugador, sé cuándo el Capítulo 15 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch15Unlocked se pone en true cuando se activan las 4 estaciones
- [ ] save.ch15Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH15", "Eventos Estacionales") se dispara
- [ ] Condición: eventosEstacionalesActivados >= totalEstacionesAño (4) y !ch15Unlocked

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de eventos estacionales  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, estacionActual = save.estacionActual ?? EstaciónActual.Primavera
- [ ] eventosEstacionalesActivados = save.eventosEstacionalesActivados ?? 0
- [ ] historialEventos = save.historialEventos ?? nuevo List<EventoEstacionalHistorial>()
- [ ] ch15Unlocked = save.ch15Unlocked ?? false
- [ ] Todos los valores de eventos se restauran correctamente

## Historia 7: Completar Evento
**Título:** Como jugador, puedo completar un evento activado  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método CompletarEvento(nombreEvento) busca en historialEventos
- [ ] Marca evento.completado = true si encuentra evento no completado con ese nombre
- [ ] Debug.Log: "[Chapter15_EventosEstacionales] Evento completado: {nombreEvento}"
- [ ] CheckCH15Progress() se verifica después de completar

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: Eventos de Inicialización
**Título:** Como sistema, GameEvents se suscribe a eventos en Initialize()  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a GameEvents.OnGameTimeChanged en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 10: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe GameEvents.OnGameTimeChanged
- [ ] historialEventos, eventosEstacionalesActivados limpieza
- [ ] Sin memory leaks de eventos

## Historia 11: Progreso Ponderado CH15
**Título:** Como jugador, el progreso CH15 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en eventosEstacionalesActivados, totalEstacionesAño, historialEventos
- [ ] Fórmula: (eventosActivados / totalEstacionesAño) * 100, clampeado 0-100
- [ ] Consistente con patrón universal de capítulos (50/30/20 distribución)

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 15 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter15_EventosEstacionales.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 13: Integración con Economía
**Título:** Como jugador, eventos otorgan oro en EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cuando se activa un evento, economyManager.AddCoins(recompensaOro) se llama
- [ ] Oro agregado en formato CLP ($XX pesos)
- [ ] Formato consistente con ChileanCurrency.Format()

## Historia 14: Integración con Progresión
**Título:** Como jugador, eventos integran con sistema de nivelación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Eventos estacionales pueden otorgar experiencia extra hacia nivel
- [ ] Completar eventos contribuye a progresión general
- [ ] No hay conflicto entre sistema de eventos y progresión de niveles

## Historia 15: Validación de Estaciones
**Título:** Como sistema, validación de estaciones del año  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] EstaciónActual solo puede ser: Primavera, Verano, Otoño, Invierno
- [ ] Valores inválidos se clampean o manejan gracefully
- [ ] UI muestra estación actual correctamente

## Historia 16: Frecuencia de Eventos
**Título:** Como jugador, la frecuencia de eventos es configurable  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalEstacionesAño es configurable (default: 4)
- [ ] Puede ajustarse a 2, 3 o 6 estaciones según necesidad
- [ ] El progreso se adapta automáticamente al número total

## Historia 17: Formato de Fecha
**Título:** Como jugador, las fechas de evento tienen formato consistente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] fechaActivacion formateado como "dd/MM/yyyy HH:mm"
- [ ] Las fechas son consistentes en todo el historial
- [ ] Formato locale-aware opcional

## Historia 18: Evento Repetido
**Título:** Como jugador, si se activa el mismo evento dos veces, se acumula  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Si se activa "Festival de Flores" dos veces, eventosEstacionalesActivados incrementa en 2
- [ ] historialEventos tiene ambas entradas (aunque sean el mismo nombre)
- [ ] completado = false para ambos hasta que se completen por separado

## Historia 19: Integración con Misiones
**Título:** Como jugador, eventos estacionales integran con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones pueden requerir activar ciertos eventos estacionales
- [ ] Progreso de misión contribuye a completado general
- [ ] Desbloqueo de misiones depende de eventos activados

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 15 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH15Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter15_EventosEstacionales.cs