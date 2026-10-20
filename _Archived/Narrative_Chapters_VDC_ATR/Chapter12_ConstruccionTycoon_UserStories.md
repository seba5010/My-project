# Historias de Usuario - VDC-ATR-012: Capítulo 12 - Campaña Completa y Fin de Juego
> ✅ = Implementado en código | ⬜ = Pendiente de implementación  
> **NOTA DE ALINEACIÓN:** El archivo histórico se nombró originalmente `Chapter12_ConstruccionTycoon`, pero la implementación canónica en código es `Chapter12_CampanaCompleta.cs` (Campaña Completa, balance final de estrellas y reputación).

## Historia 1: Inicialización del Capítulo 12
**Título:** Como jugador, el capítulo 12 se inicializa correctamente y restaura el estado de campaña  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `campañaGlobalCompletada = save.campañaGlobalCompletada ?? false`
- ✅ `capitulosDesbloqueados = save.capitulosDesbloqueados ?? 0`
- ✅ `estrellasFinales = save.estrellasFinales ?? 0`
- ✅ `puntuacionFinalTotal = save.puntuacionFinalTotal ?? 0`
- ✅ `finalesPosibles = save.finalesPosibles ?? new List<string>()`
- ✅ `SincronizarCapitulosDesbloqueados()` inicializa el conteo
- ✅ Suscripción a eventos: `ChapterUnlockedEvents.OnChapterUnlocked += HandleChapterUnlocked`
- ✅ Debug log: `"[Chapter12_CampanaCompleta] Capítulo 12 inicializado"`

## Historia 2: Detección y Marcado de Capítulos Desbloqueados
**Título:** Como jugador, desbloquear cualquier capítulo actualiza el progreso global de la campaña  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `HandleChapterUnlocked(string chapterId, string chapterName)` recibe el evento global
- ✅ `MarcarCapituloDesbloqueado(string nombreCapitulo)` extrae el número y añade al contador
- ✅ `ExtraerNumeroCapitulo(string nombreCapitulo)` parsea dígitos correctamente (ej: "CH03" → 3)
- ✅ `capitulosDesbloqueados = Mathf.Min(capitulosDesbloqueados + 1, totalCapítulosCampaña)` respeta tope (12)
- ✅ Recalcula la puntuación final automáticamente

## Historia 3: Cálculo Dinámico de Puntuación Final
**Título:** Como jugador, mi puntuación final combina capítulos, estrellas y reputación real  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CalcularPuntuacionFinal()` calcula sobre base de 100 puntos
- ✅ Factor 1 (Capítulos - 40 pts máx): `40f * capitulosDesbloqueados / totalCapítulosCampaña`
- ✅ Factor 2 (Estrellas - 30 pts máx): `30f * estrellasFinales / estrellasMaximas`
- ✅ Factor 3 (Reputación - 30 pts máx): conectado dinámicamente con `Chapter07_ReputacionReseñas` o `save.calificacionPromedio`
- ✅ `puntuacionFinalTotal` asignado y persistido

## Historia 4: Consulta de Estado y Métricas de Fin de Juego
**Título:** Como jugador o sistema, puedo consultar las métricas finales de campaña  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `IsCampañaGlobalCompletada()` retorna boolean de estado
- ✅ `GetCapitulosDesbloqueados()` retorna capítulos completados de 12
- ✅ `GetEstrellasFinales()` retorna estrellas (1-5)
- ✅ `GetPuntuacionFinalTotal()` retorna puntuación calculada

## Historia 5: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja capítulos, estrellas y puntuación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Capítulos desbloqueados (40% ponderado): `40f * capitulosDesbloqueados / totalCapítulosCampaña`
- ✅ Estrellas finales (30% ponderado): `30f * estrellasFinales / estrellasMaximas`
- ✅ Puntuación total (30% ponderado): `30f * puntuacionFinalTotal / 100f`

## Historia 6: Limpieza y Desuscripción en OnDestroy
**Título:** Como sistema, los eventos de desbloqueo se desuscriben al destruir el componente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `ChapterUnlockedEvents.OnChapterUnlocked -= HandleChapterUnlocked`
- ✅ Previene memory leaks y llamadas sobre instancias destruidas

## Historia 7: Eventos Estáticos y Compatibilidad
**Título:** Como desarrollador, el capítulo provee su propia clase de eventos estáticos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ Clase estática `Chapter12Events` con `OnCH12Unlocked` y `TriggerCH12Unlocked()`
- ✅ `CampaignContract campaignContract` asignable desde Inspector
- ✅ Compatible con `SaveData`, `Chapter07_ReputacionReseñas` y `ChapterUnlockedEvents`

---
*Verificado contra código fuente real de `Chapter12_CampanaCompleta.cs`*