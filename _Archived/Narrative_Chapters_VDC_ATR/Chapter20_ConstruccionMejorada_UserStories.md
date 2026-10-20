# Historias de Usuario - VDC-ATR-020: Capítulo 20 - Sistema de Construcción Mejorado
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 20
**Título:** Como jugador, el capítulo 20 se inicializa correctamente y restaura la cuadrícula  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalMueblesColocados = save.totalMueblesColocados ?? 0`
- ✅ `totalColocacionesFallidas = save.totalColocacionesFallidas ?? 0`
- ✅ `ocupacionGrilla = save.ocupacionGrilla ?? new Dictionary<string, bool>()`
- ✅ `historialColocaciones = save.historialColocaciones ?? new List<HistorialColocacion>()`
- ✅ `ch20Unlocked = save.ch20Unlocked ?? false`
- ✅ Si la grilla está vacía, llama a `InicializarOcupacionGrilla()` (10x10 = 100 casillas)
- ✅ Debug log: `"[Chapter20_ConstruccionMejorada] Capítulo 20 inicializado"`

## Historia 2: Validación de Ocupación y Colocación en Grilla
**Título:** Como jugador, colocar muebles valida que la celda esté libre antes de ocupar  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `ColocarMueble(string nombreElemento, Vector2 posicionGrilla, int rotacion)`
- ✅ Si la celda está ocupada: `totalColocacionesFallidas++`, log de advertencia y retorna `false`
- ✅ Si la celda está libre: `ocupacionGrilla[clave] = true`, `totalMueblesColocados++`
- ✅ Registra `HistorialColocacion` con `posicionGrilla`, `rotacion`, `exitoso = true`
- ✅ Historial limitado a 50 elementos
- ✅ Persiste en save y llama a `CheckCH20Progress()`

## Historia 3: Desocupar Celdas al Remover Mobiliario
**Título:** Como jugador, remover muebles libera la celda para futuras construcciones  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `RemoverMueble(Vector2 posicionGrilla)` libera la casilla: `ocupacionGrilla[clave] = false`
- ✅ Actualiza el save inmediatamente
- ✅ Permite reconfigurar el layout del comedor y la cocina

## Historia 4: Rotación de Mobiliario 2D
**Título:** Como jugador, rotar muebles actualiza la orientación lógica (0°, 90°, 180°, 270°)  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `RotarMueble(Vector2 posicionGrilla, int nuevaRotacion)` actualiza el registro de rotación
- ✅ Preserva la integridad visual top-down / isométrica sin rotar ejes indebidos
- ✅ Actualiza el save

## Historia 5: Desbloqueo del Capítulo 20
**Título:** Como jugador, sé cuándo el Capítulo 20 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH20Progress()` evalúa condición: `totalMueblesColocados >= 15 && !ch20Unlocked`
- ✅ Al cumplirse: `ch20Unlocked = true`
- ✅ Guarda `ch20Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH20", "Construcción Mejorada")`
- ✅ Debug log: `"[Chapter20_ConstruccionMejorada] CH20 desbloqueado: 15 muebles colocados"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja muebles colocados, ocupación y tasa de éxito  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Muebles colocados (50% ponderado): `50f * totalMueblesColocados / 15f` (máx 50% a 15 muebles)
- ✅ Ocupación de grilla (30% ponderado): porcentaje de celdas ocupadas de 100
- ✅ Tasa de éxito (20% ponderado): `20f * (totalColocaciones / totalIntentos)`

---
*Verificado contra código fuente real de `Chapter20_ConstruccionMejorada.cs`*