# Historias de Usuario - VDC-ATR-023: Capítulo 23 - Sistema de Audio Completo
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 23
**Título:** Como jugador, el capítulo 23 se inicializa correctamente y restaura volúmenes y métricas de audio  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalPistasMusica = save.totalPistasMusica ?? 0`
- ✅ `totalSFX = save.totalSFX ?? 0`
- ✅ `volumenMusica = save.volumenMusica ?? 0.7f`
- ✅ `volumenSFX = save.volumenSFX ?? 0.8f`
- ✅ `ch23Unlocked = save.ch23Unlocked ?? false`
- ✅ `historialReproduccion = save.historialReproduccion ?? new List<HistorialAudio>()`
- ✅ Debug log: `"[Chapter23_AudioCompleto] Capítulo 23 inicializado"`

## Historia 2: Biblioteca de Pistas y Playlist Ambiental
**Título:** Como jugador, dispongo de una selección de música ambiental cozy y relajante  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `playlistAmbiental` incluye 5 pistas temáticas:
  * "track_cozy_morning_elqui"
  * "track_restaurant_bustle"
  * "track_vicuna_afternoon"
  * "track_sunset_valle"
  * "track_night_under_stars"
- ✅ `ReproducirSiguientePistaAmbiental()` rota las canciones y sincroniza volumen con `AudioManager.Instance`

## Historia 3: Reproducción de Música y SFX con Trazabilidad
**Título:** Como jugador, la reproducción de pistas y efectos se registra en el historial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `ReproducirMusica(string nombrePista, float volumen)` incrementa `totalPistasMusica++`
- ✅ `ReproducirSFX(string nombreSFX, float volumen)` incrementa `totalSFX++`
- ✅ Crea entrada `HistorialAudio` con `tipoAudio`, `nombrePista`, `tiempoReproduccion`, `volumenUsado`
- ✅ Historial limitado a 100 reproducciones (`RemoveAt(0)` si excede)
- ✅ Persiste en save y llama a `CheckCH23Progress()`

## Historia 4: Control Separado de Volúmenes
**Título:** Como jugador, puedo ajustar los volúmenes de música y efectos independientemente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `SetVolumenMusica(float nuevoVolumen)` actualiza `volumenMusica`
- ✅ `SetVolumenSFX(float nuevoVolumen)` actualiza `volumenSFX`
- ✅ Sincroniza en tiempo real con `SaveManager.Instance?.CurrentSave`

## Historia 5: Desbloqueo del Capítulo 23
**Título:** Como jugador, sé cuándo el Capítulo 23 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH23Progress()` evalúa condición: `totalPistasMusica >= pistasMusicaMeta && totalSFX >= sfxMeta && !ch23Unlocked` (metas: 20 pistas, 50 SFX)
- ✅ Al cumplirse: `ch23Unlocked = true`
- ✅ Guarda `ch23Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH23", "Audio Completo")`
- ✅ Debug log: `"[Chapter23_AudioCompleto] CH23 desbloqueado: Metas de audio alcanzadas"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja pistas reproducidas y efectos sonoros  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Pistas de música (50% ponderado): `50f * totalPistasMusica / pistasMusicaMeta` (máx 50% a 20 pistas)
- ✅ Efectos SFX (50% ponderado): `50f * totalSFX / sfxMeta` (máx 50% a 50 SFX)

---
*Verificado contra código fuente real de `Chapter23_AudioCompleto.cs`*