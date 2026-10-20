# Historias de Usuario - VDC-ATR-016: Capítulo 16 - Sistema de Mini-juegos Opcionales
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 16
**Título:** Como jugador, el capítulo 16 se inicializa correctamente y restaura mini-juegos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalMiniJuegosJugados = save.totalMiniJuegosJugados ?? 0`
- ✅ `totalMiniJuegosGanados = save.totalMiniJuegosGanados ?? 0`
- ✅ `miniJuegosDisponibles = save.miniJuegosDisponibles ?? new List<DefinicionMiniJuego>()`
- ✅ `ch16Unlocked = save.ch16Unlocked ?? false`
- ✅ Si la lista está vacía, llama a `InicializarMiniJuegosPorDefecto()`
- ✅ Debug log: `"[Chapter16_MiniJuegosOpcionales] Capítulo 16 inicializado"`

## Historia 2: Catálogo de Mini-juegos Culinarios
**Título:** Como jugador, cuento con variedad de mini-juegos temáticos de cocina  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `InicializarMiniJuegosPorDefecto()` crea 4 modalidades:
  * "Timing de Fuego" (Timing, 50 CLP, 25 XP)
  * "Memoria de Ingredientes" (Memoria, 75 CLP, 35 XP)
  * "Puzzle de Platos" (Puzzle, 100 CLP, 50 XP)
  * "Cocina Rápida" (CocinaRapida, 125 CLP, 60 XP)
- ✅ Enum `TipoMiniJuego`: `Timing`, `Memoria`, `Puzzle`, `CocinaRapida`

## Historia 3: Ejecución de Mini-juegos por Nombre
**Título:** Como jugador, puedo participar en un mini-juego y recibir recompensas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `JugarMiniJuego(string nombreMiniJuego)` busca y ejecuta el juego
- ✅ Si gana: `totalMiniJuegosJugados++`, `totalMiniJuegosGanados++`, `juego.desbloqueado = true`, `juego.puntuacionActual = juego.puntuacionRequerida`
- ✅ Si pierde: `totalMiniJuegosJugados++`
- ✅ Persiste `totalMiniJuegosJugados`, `totalMiniJuegosGanados` y `miniJuegosDisponibles` en el save
- ✅ Llama a `CheckCH16Progress()`

## Historia 4: Mecánica QTE Táctil y Calidad "Estrella Dorada"
**Título:** Como jugador móvil, puedo realizar un QTE táctil para lograr calidad "Estrella Dorada"  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `EjecutarQTECocinaTactil(float precisionTactil)` evalúa precisión de toque/swipe
- ✅ Si `precisionTactil >= 0.85f`: calidad Estrella Dorada, `totalMiniJuegosGanados++`
- ✅ Debug log: `"[Chapter16_MiniJuegosOpcionales] ¡QTE Perfecto! Calidad Estrella Dorada obtenida."`
- ✅ Persiste en save y llama a `CheckCH16Progress()`

## Historia 5: Desbloqueo del Capítulo 16
**Título:** Como jugador, sé cuándo el Capítulo 16 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH16Progress()` evalúa condición: `totalMiniJuegosGanados >= totalMiniJuegosMeta && !ch16Unlocked` (meta: 10)
- ✅ Al cumplirse: `ch16Unlocked = true`
- ✅ Guarda `ch16Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH16", "Mini-juegos Opcionales")`
- ✅ Debug log: `"[Chapter16_MiniJuegosOpcionales] CH16 desbloqueado: 10 mini-juegos ganados"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja juegos ganados, jugados y tasa de éxito  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Mini-juegos ganados (60% ponderado): `60f * totalMiniJuegosGanados / totalMiniJuegosMeta` (máx 60% a 10 ganados)
- ✅ Mini-juegos jugados (25% ponderado): `25f * totalMiniJuegosJugados / 20f`
- ✅ Tasa de éxito (15% ponderado): `15f * (totalMiniJuegosGanados / totalMiniJuegosJugados)`

---
*Verificado contra código fuente real de `Chapter16_MiniJuegosOpcionales.cs`*