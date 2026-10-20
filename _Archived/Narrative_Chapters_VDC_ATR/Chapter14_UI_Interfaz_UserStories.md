# Historias de Usuario - VDC-ATR-014: Capítulo 14 - Sistema de Logros y Trofeos
> ✅ = Implementado en código | ⬜ = Pendiente de implementación  
> **NOTA DE ALINEACIÓN:** El archivo histórico se nombró originalmente `Chapter14_UI_Interfaz`, pero la implementación canónica en código es `Chapter14_LogrosTrofeos.cs` (Sistema de Logros, Trofeos y Recompensas por Hitos).

## Historia 1: Inicialización del Capítulo 14
**Título:** Como jugador, el capítulo 14 se inicializa correctamente y restaura los logros  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalLogrosDesbloqueados = save.totalLogrosDesbloqueados ?? 0`
- ✅ `definicionesLogros = save.definicionesLogros ?? new List<LogroDefinicion>()`
- ✅ `ch14Unlocked = save.ch14Unlocked ?? false`
- ✅ `progresoGeneral = save.progresoGeneral ?? 0f`
- ✅ Si la lista de logros está vacía, llama a `InicializarLogrosPorDefecto()`
- ✅ Debug log: `"[Chapter14_LogrosTrofeos] Capítulo 14 inicializado"`

## Historia 2: Catálogo de Logros por Categoría
**Título:** Como jugador, tengo un conjunto variado de logros por dominios culinarios y de gestión  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `InicializarLogrosPorDefecto()` genera 30 logros
- ✅ Enum `TipoLogro`: `ServirPlatos`, `CocinarRecetas`, `AtenderClientes`, `DineroGanado`, `Niveles`, `Misiones`, `Reseñas`, `Ingredientes`
- ✅ Cada logro define `nombreLogro`, `descripcionLogro`, `progresoRequerido = 100`, `recompensaOro` y `recompensaXP`

## Historia 3: Desbloqueo y Avance Incremental de Logros
**Título:** Como jugador, mis acciones en el restaurante avanzan o desbloquean logros  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `DesbloquearLogro(string nombreLogro)` marca `desbloqueado = true` y `progresoActual = progresoRequerido`
- ✅ Incrementa `totalLogrosDesbloqueados++`
- ✅ `AvanzarProgresoLogro(string nombreLogro, int incremento)` suma al progreso actual y desbloquea automáticamente al llegar a la meta
- ✅ Actualiza `totalLogrosDesbloqueados` y `definicionesLogros` en el save
- ✅ Llama a `CheckCH14Progress()`

## Historia 4: Desbloqueo del Capítulo 14
**Título:** Como jugador, sé cuándo el Capítulo 14 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH14Progress()` evalúa condición: `totalLogrosDesbloqueados >= 15 && !ch14Unlocked`
- ✅ Al cumplirse: `ch14Unlocked = true`
- ✅ Guarda `ch14Unlocked = true` y catálogo completo en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH14", "Logros y Trofeos")`
- ✅ Debug log: `"[Chapter14_LogrosTrofeos] CH14 desbloqueado: 15 logros completados"`

## Historia 5: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja logros y porcentaje acumulado  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Logros desbloqueados (70% ponderado): `70f * totalLogrosDesbloqueados / totalLogrosDisponibles` (máx 70% a 30 logros)
- ✅ Progreso acumulado (30% ponderado): `30f * progresoGeneral / 100f`

## Historia 6: Arquitectura y Persistencia
**Título:** Como desarrollador, el capítulo es modular y desacoplado  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ Clase estática `Chapter14Events` con `OnCH14Unlocked` y `TriggerCH14Unlocked()`
- ✅ `CampaignContract campaignContract` asignable desde Inspector
- ✅ `LogroDefinicion` serializable en JSON

---
*Verificado contra código fuente real de `Chapter14_LogrosTrofeos.cs`*