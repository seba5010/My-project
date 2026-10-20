# Historias de Usuario - VDC-ATR-015: Capítulo 15 - Sistema de Eventos Estacionales
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 15
**Título:** Como jugador, el capítulo 15 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `estacionActual = save.estacionActual ?? EstaciónActual.Primavera`
- ✅ `eventosEstacionalesActivados = save.eventosEstacionalesActivados ?? 0`
- ✅ `historialEventos = save.historialEventos ?? new List<EventoEstacionalHistorial>()`
- ✅ `ch15Unlocked = save.ch15Unlocked ?? false`
- ✅ Si no hay save previo, ejecuta `SincronizarEstacionConFechaReal()`
- ✅ Suscripción a: `GameEvents.OnGameTimeChanged += OnGameTimeChanged`
- ✅ Debug log: `"[Chapter15_EventosEstacionales] Capítulo 15 inicializado. Estación: {estacionActual}"`

## Historia 2: Sincronización de Calendario Real
**Título:** Como jugador, las estaciones se sincronizan con las fechas reales del hemisferio sur (Valle del Elqui)  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `SincronizarEstacionConFechaReal()` mapea el mes y día actual de `System.DateTime.Now`
- ✅ Verano: 21 de Diciembre a 20 de Marzo
- ✅ Otoño: 21 de Marzo a 20 de Junio
- ✅ Invierno: 21 de Junio a 20 de Septiembre
- ✅ Primavera: 21 de Septiembre a 20 de Diciembre
- ✅ Activa automáticamente los eventos de la estación calculada

## Historia 3: Cambio de Estación Dinámico y Activación de Eventos
**Título:** Como jugador, los cambios de estación activan eventos temáticos con recompensas en CLP  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnGameTimeChanged(EstaciónActual nuevaEstación)` recibe notificación y actualiza `estacionActual`
- ✅ `ActivarEventosEstacionales()` despacha por switch según `estacionActual`:
  * Primavera: "Festival de Flores", recompensa 100 CLP
  * Verano: "Fiesta de Mediodía", recompensa 150 CLP
  * Otoño: "Cosecha de Otoño", recompensa 200 CLP
  * Invierno: "Festival de Invierno", recompensa 250 CLP
- ✅ Llama a `CheckCH15Progress()`

## Historia 4: Historial de Eventos Estacionales
**Título:** Como sistema, el historial de eventos se persiste y mantiene un tamaño controlado  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `ActivarEvento(string eventoNombre, int recompensaOro)` crea `EventoEstacionalHistorial`
- ✅ Guarda: `fechaActivacion`, `estacion`, `eventoNombre`, `completado = false`, `recompensaOro`
- ✅ Límite suave de 20 eventos: `if (historialEventos.Count > 20) historialEventos.RemoveAt(0)`
- ✅ Persiste `estacionActual`, `eventosEstacionalesActivados` e `historialEventos` en el save

## Historia 5: Desbloqueo del Capítulo 15
**Título:** Como jugador, sé cuándo el Capítulo 15 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH15Progress()` evalúa condición: `eventosEstacionalesActivados >= totalEstacionesAño && !ch15Unlocked`
- ✅ Al cumplirse: `ch15Unlocked = true`
- ✅ Guarda `ch15Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH15", "Eventos Estacionales")`
- ✅ Debug log: `"[Chapter15_EventosEstacionales] CH15 desbloqueado: Eventos de las 4 estaciones activados"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja eventos activados, completados y estación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Eventos activados (50% ponderado): `50f * eventosEstacionalesActivados / totalEstacionesAño` (máx 50% a 4 estaciones)
- ✅ Porcentaje completados (30% ponderado): `30f * eventosCompletados / historialEventos.Count`
- ✅ Estación actual (20% ponderado): `20f * (int)estacionActual / 3f`

## Historia 7: Limpieza de Eventos en OnDestroy
**Título:** Como sistema, los eventos de tiempo se desuscriben al destruir el componente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `GameEvents.OnGameTimeChanged -= OnGameTimeChanged`
- ✅ Sin fugas de memoria

---
*Verificado contra código fuente real de `Chapter15_EventosEstacionales.cs`*