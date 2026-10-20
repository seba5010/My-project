# Historias de Usuario - VDC-ATR-013: Capítulo 13 - Sistema de Misiones y Questlines
> ✅ = Implementado en código | ⬜ = Pendiente de implementación  
> **NOTA DE ALINEACIÓN:** El archivo histórico se nombró originalmente `Chapter13_SistemaCalidad`, pero la implementación canónica en código es `Chapter13_SistemaMisiones.cs` (Sistema de Misiones principales, secundarias y ScriptableObjects MissionSO).

## Historia 1: Inicialización del Capítulo 13
**Título:** Como jugador, el capítulo 13 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalMisionesCompletadas = save.totalMisionesCompletadas ?? 0`
- ✅ `totalMisionesActivas = save.totalMisionesActivas ?? 0`
- ✅ `listaMisiones = save.listaMisiones ?? new List<MissionSO>()`
- ✅ `ch13Unlocked = save.ch13Unlocked ?? false`
- ✅ Suscripción a eventos: `GameEvents.OnMissionStarted`, `GameEvents.OnMissionCompleted`
- ✅ Debug log: `"[Chapter13_SistemaMisiones] Capítulo 13 inicializado"`

## Historia 2: Inicio y Seguimiento de Misión Activa
**Título:** Como jugador, iniciar una misión incrementa las misiones activas y verifica el progreso  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnMissionStarted(MissionSO mission)` se dispara al aceptar una misión
- ✅ Protección contra null: si `mission == null` retorna de inmediato
- ✅ `totalMisionesActivas++` incrementa el contador
- ✅ Llama a `CheckCH13Progress()`

## Historia 3: Completar Misión y Otorgar Recompensas
**Título:** Como jugador, completar una misión actualiza los contadores y persiste las recompensas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnMissionCompleted(MissionSO mission, int reward)` se dispara al finalizar
- ✅ `totalMisionesActivas--` y `totalMisionesCompletadas++`
- ✅ Actualiza `totalMisionesCompletadas` y `totalMisionesActivas` en el save
- ✅ Llama a `CheckCH13Progress()`

## Historia 4: Gestión de Lista de Misiones
**Título:** Como diseñador y sistema, puedo registrar misiones en la lista del capítulo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `AgregarMision(MissionSO mission)` previene duplicados (`!listaMisiones.Contains(mission)`)
- ✅ `MissionSO` define ScriptableObject con `nombreMision`, `descripcionMision`, `objetivoPrincipal`, `progresoActual`, `recompensaOro`, `recompensaXP` y `tiempoLimiteMinutos`
- ✅ `MissionSO.PuedeCompletarse()` verifica que `progresoActual >= 100 && !completada`

## Historia 5: Desbloqueo del Capítulo 13
**Título:** Como jugador, sé cuándo el Capítulo 13 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH13Progress()` evalúa condición: `totalMisionesCompletadas >= 10 && !ch13Unlocked`
- ✅ Al cumplirse: `ch13Unlocked = true`
- ✅ Guarda `ch13Unlocked = true`, `totalMisionesCompletadas`, `totalMisionesActivas` y `listaMisiones` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH13", "Sistema de Misiones")`
- ✅ Debug log: `"[Chapter13_SistemaMisiones] CH13 desbloqueado: 10 misiones completadas"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja misiones completadas y activas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entero entre 0 y 100
- ✅ Misiones completadas (50% ponderado): `50f * totalMisionesCompletadas / totalMisionesCampaña` (máx 50% a 20 misiones)
- ✅ Misiones activas (25% ponderado): `25f * totalMisionesActivas / 5f`
- ✅ Progreso promedio de misiones (25% ponderado): porcentaje de misiones completadas dentro de `listaMisiones`

## Historia 7: Limpieza de Eventos en OnDestroy
**Título:** Como sistema, los eventos de misiones se desuscriben al destruir el componente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `GameEvents.OnMissionStarted -= OnMissionStarted`
- ✅ `OnDestroy()` desuscribe `GameEvents.OnMissionCompleted -= OnMissionCompleted`
- ✅ Sin memory leaks

---
*Verificado contra código fuente real de `Chapter13_SistemaMisiones.cs`*