# Historias de Usuario - VDC-ATR-018: Capítulo 18 - Guardado Avanzado y Backup
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 18
**Título:** Como jugador, el capítulo 18 se inicializa correctamente y restaura los metadatos de guardado  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalPartidasGuardadas = save.totalPartidasGuardadas ?? 0`
- ✅ `ultimaRanuraUsada = save.ultimaRanuraUsada ?? 0`
- ✅ `historialGuardados = save.historialGuardados ?? new List<DatosGuardadoHistorial>()`
- ✅ `ch18Unlocked = save.ch18Unlocked ?? false`
- ✅ `usarCompresion = save.usarCompresion ?? true`
- ✅ Debug log: `"[Chapter18_GuardadoAvanzado] Capítulo 18 inicializado"`

## Historia 2: Gestión de Ranuras de Guardado y Validación
**Título:** Como jugador, puedo guardar en ranuras específicas (1 a 3) con validación de rango  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GuardarJuego(int nombreRanura)` valida que `nombreRanura` esté entre 1 y 3
- ✅ Si está fuera de rango: log de error y retorna `false`
- ✅ Actualiza `ultimaRanuraUsada = nombreRanura` y `totalPartidasGuardadas++`
- ✅ Registra `DatosGuardadoHistorial` con `fechaGuardado`, `tamañoArchivoKB`, `exitoso = true` y nombre de ranura
- ✅ Historial limitado a últimos 10 guardados (`RemoveAt(0)` si excede)
- ✅ Llama a `GuardarEnSistemaReal()` y `CheckCH18Progress()`

## Historia 3: Carga de Partida por Ranura
**Título:** Como jugador, puedo cargar una ranura guardada  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CargarJuego(int nombreRanura)` valida rango (1-3)
- ✅ Llama a `CargarDelSistemaReal(nombreRanura)`
- ✅ Sincroniza estado con `SaveManager.Instance?.CurrentSave`
- ✅ Llama a `CheckCH18Progress()`

## Historia 4: Migración de Versiones Anteriores (v1..v10 → v11)
**Título:** Como sistema, partidas creadas en versiones anteriores migran de forma segura a la versión vigente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `MigrarVersionGuardadoSiEsNecesario()` compara `save.version` con `SaveManager.CURRENT_SAVE_VERSION` (11)
- ✅ Si `versionActual < SaveManager.CURRENT_SAVE_VERSION`, ejecuta migración y guarda
- ✅ Protege los datos del jugador contra pérdidas o desincronizaciones de esquema

## Historia 5: Desbloqueo del Capítulo 18
**Título:** Como jugador, sé cuándo el Capítulo 18 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH18Progress()` evalúa condición: `totalPartidasGuardadas >= 5 && !ch18Unlocked`
- ✅ Al cumplirse: `ch18Unlocked = true`
- ✅ Guarda `ch18Unlocked = true`, `totalPartidasGuardadas`, `ultimaRanuraUsada` e `historialGuardados`
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH18", "Guardado Avanzado")`
- ✅ Debug log: `"[Chapter18_GuardadoAvanzado] CH18 desbloqueado: 5 partidas guardadas"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja guardados, ranuras utilizadas y compresión  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Partidas guardadas (50% ponderado): `50f * totalPartidasGuardadas / 5f` (máx 50% a 5 guardados)
- ✅ Última ranura usada (25% ponderado): `25f * ultimaRanuraUsada / 3f`
- ✅ Compresión activa (25% ponderado): 25 puntos adicionales si `usarCompresion` está activo

---
*Verificado contra código fuente real de `Chapter18_GuardadoAvanzado.cs`*