# Historias de Usuario - VDC-ATR-019: Capítulo 19 - Tutorial Onboarding
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 19
**Título:** Como jugador, el capítulo 19 se inicializa correctamente y restaura el estado del tutorial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalTutorialesCompletados = save.totalTutorialesCompletados ?? 0`
- ✅ `tutorialActualIndex = save.tutorialActualIndex ?? 0`
- ✅ `pasosTutorialActual = save.pasosTutorialActual ?? new List<PasoTutorial>()`
- ✅ `historialTutoriales = save.historialTutoriales ?? new List<string>()`
- ✅ `ch19Unlocked = save.ch19Unlocked ?? false`
- ✅ Si no hay pasos, llama a `InicializarTutorialPorDefecto()`
- ✅ Debug log: `"[Chapter19_TutorialOnboarding] Capítulo 19 inicializado"`

## Historia 2: Flujo Guiado de 10 Pasos de Aprendizaje
**Título:** Como nuevo jugador, dispongo de 10 pasos claros que me guían en las mecánicas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `InicializarTutorialPorDefecto()` crea los 10 pasos guiados
- ✅ Estructura `PasoTutorial`: `pasoID`, `textoMostrar`, `tipoInteraccion`, `elementoObjetivo`, `completado`
- ✅ Enum `TipoInteraccion`: `Click`, `Arrastre`, `Esperar`, `Ninguno`

## Historia 3: Avance y Completado de Pasos
**Título:** Como jugador, interactuar con el juego avanza el paso actual del tutorial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `AvanzarPasoTutorial()` marca `pasosTutorialActual[tutorialActualIndex].completado = true`
- ✅ `tutorialActualIndex++` avanza al siguiente paso
- ✅ Si alcanza el final de los pasos, llama automáticamente a `CompletarTutorial()`
- ✅ Actualiza save y llama a `CheckCH19Progress()`

## Historia 4: Conclusión del Tutorial
**Título:** Como jugador, finalizar el tutorial registra el hito y desbloquea el capítulo  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CompletarTutorial()` incrementa `totalTutorialesCompletados++`
- ✅ Agrega registro a `historialTutoriales`
- ✅ Actualiza `totalTutorialesCompletados` e `historialTutoriales` en el save
- ✅ Llama a `CheckCH19Progress()`

## Historia 5: Desbloqueo del Capítulo 19
**Título:** Como jugador, sé cuándo el Capítulo 19 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH19Progress()` evalúa condición: `totalTutorialesCompletados >= 1 && !ch19Unlocked`
- ✅ Al cumplirse: `ch19Unlocked = true`
- ✅ Guarda `ch19Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH19", "Tutorial Onboarding")`
- ✅ Debug log: `"[Chapter19_TutorialOnboarding] CH19 desbloqueado: Tutorial completado"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja el tutorial completado y los pasos superados  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Tutorial completado (50% ponderado): `50f * totalTutorialesCompletados / 1f` (máx 50% al completar)
- ✅ Pasos del tutorial (50% ponderado): porcentaje de pasos completados en `pasosTutorialActual`

---
*Verificado contra código fuente real de `Chapter19_TutorialOnboarding.cs`*