# Historias de Usuario - VDC-ATR-023: Capítulo 23 - Audio Completo

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 23 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalPistasMusica, totalSFX, volumenMusica, volumenSFX, ch23Unlocked se cargan del save
- [ ] Debug log: "[Chapter23_AudioCompleto] Capítulo 23 inicializado"
- [ ] Si historialReproduccion.Count == 0, mantener vacío (no inicializar con datos por defecto)
- [ ] Verificación de progreso CheckCH23Progress() después de inicializar

## Historia 2: Reproducir Música
**Título:** Como jugador, puedo reproducir una pista de música  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método ReproducirMusica(nombrePista, volumen) ejecutado
- [ ] Si volumen >= 0, volumenMusica = volumen (actualizar volumen)
- [ ] totalPistasMusica++ después de reproducir
- [ ] HistorialAudio creado con: tipoAudio = "musica", nombrePista, tiempoReproduccion = Time.time, volumenUsado = volumenMusica
- [ ] historialReproduccion.Add(historial) añade al historial
- [ ] Si historialReproduccion.Count > 100, RemoveAt(0) para limitar a últimas 100
- [ ] Actualizar save: totalPistasMusica, volumenMusica, ch23Unlocked, historialReproduccion
- [ ] CheckCH23Progress() se llama después de reproducir

## Historia 3: Reproducir SFX
**Título:** Como jugador, puedo reproducir un efecto de sonido  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método ReproducirSFX(nombreSFX, volumen) ejecutado
- [ ] Si volumen >= 0, volumenSFX = volumen (actualizar volumen)
- [ ] totalSFX++ después de reproducir
- [ ] HistorialAudio creado con: tipoAudio = "sfx", nombrePista = nombreSFX, tiempoReproduccion = Time.time, volumenUsado = volumenSFX
- [ ] historialReproduccion.Add(historial) añade al historial
- [ ] Si historialReproduccion.Count > 100, RemoveAt(0) para limitar a últimas 100
- [ ] Actualizar save: totalSFX, volumenSFX, ch23Unlocked, historialReproduccion
- [ ] CheckCH23Progress() se llama después de reproducir

## Historia 4: Desbloqueo del Capítulo 23
**Título:** Como jugador, sé cuándo el Capítulo 23 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch23Unlocked se pone en true cuando totalPistasMusica >= pistasMusicaMeta (default 20) Y totalSFX >= sfxMeta (default 50) y !ch23Unlocked
- [ ] save.ch23Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH23", "Audio Completo") se dispara
- [ ] Condición: totalPistasMusica >= 20 Y totalSFX >= 50 y !ch23Unlocked

## Historia 5: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de audio  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalPistasMusica = save.totalPistasMusica ?? 0
- [ ] totalSFX = save.totalSFX ?? 0
- [ ] volumenMusica = save.volumenMusica ?? 0.7f
- [ ] volumenSFX = save.volumenSFX ?? 0.8f
- [ ] ch23Unlocked = save.ch23Unlocked ?? false
- [ ] historialReproduccion = save.historialReproduccion ?? nuevo List<HistorialAudio>()
- [ ] Todo el estado de audio se restaura correctamente

## Historia 6: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 7: Eventos de Inicialización
**Título:** Como sistema, Initialize() carga configuración de volumen del save  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si save.volumenMusica tiene valor, usarlo; si no, default 0.7f
- [ ] Si save.volumenSFX tiene valor, usarlo; si no, default 0.8f
- [ ] Volúmenes se restauran correctamente al cargar juego

## Historia 8: Build y Compilación
**Título:** Como desarrollador, el capítulo 23 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter23_AudioCompleto.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 9: Integración con Misiones
**Título:** Como jugador, audio integra con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Reproducción de música/SFX puede contribuir al progreso de misión
- [ ] Algunas misiones pueden requerir reproducir cierta cantidad de audio
- [ ] totalPistasMusica y totalSFX contribuyen a objetivos de misión

## Historia 10: Volumen Rango 0-1
**Título:** Como jugador, los volúmenes están en rango 0-1  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] volumenMusica y volumenSFX son valores float entre 0.0 y 1.0
- [ ] Valores fuera de rango se clampean o manejan gracefully
- [ ] UI refleja valores actuales de volumen

## Historia 11: Historial de Reproducción Limitado
**Título:** Como jugador, el historial de reproducción se mantiene limitado  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialReproduccion limitado a últimas 100 reproducciones
- [ ] Si > 100, RemoveAt(0) remueve el más antiguo
- [ ] Los 100 más recientes siempre están disponibles

## Historia 12: Tipo de Audio
**Título:** Como sistema, distingue entre música y SFX  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialReproduccion[tipoAudio] es "musica" o "sfx"
- [ ] Cada reproducción registra correctamente el tipo
- [ ] Permite estadísticas separadas por tipo

## Historia 13: Progreso Ponderado CH23
**Título:** Como jugador, el progreso CH23 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Fórmula: pistas de música (50%) + SFX (30%) + configuración de volumen (20%)
- [ ] currentPoints += Mathf.RoundToInt(50f * totalPistasMusica / pistasMusicaMeta) - max 50%
- [ ] currentPoints += Mathf.RoundToInt(30f * totalSFX / sfxMeta) - max 30%
- [ ] currentPoints += Mathf.RoundToInt(20f * (volumenMusica + volumenSFX) / 2f * 100f / 1f) - max 20%
- [ ] Mathf.Clamp(currentPoints, 0, 100) asegura rango 0-100
- [ ] Consistente con patrón universal adaptado (50/30/20)

## Historia 14: Progreso por Volumen
**Título:** Como jugador, configuración de volumen afecta progreso  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Promedio de volúmenes: (volumenMusica + volumenSFX) / 2
- [ ] Si ambos = 1.0, progreso volumen = 20% máximo
- [ ] Si ambos = 0.0, progreso volumen = 0%
- [ ] Progreso suave a medida que ajustan volumen

## Historia 15: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (verificar eventos que desuscribir si aplica)
- [ ] totalPistasMusica, totalSFX, volúmenes, historial limpieza
- [ ] Sin memory leaks de datos de audio

## Historia 16: Integración con Economía
**Título:** Como jugador, audio integra con EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Reproducción de audio puede generar ingresos indirectos (atmósfera, retención)
- [ ] No hay costo directo por reproducir audio
- [ ] Sistema consistente con capítulo 21

## Historia 17: Múltiples Reproducciones Mismo Audio
**Título:** Como jugador, se pueden reproducir múltiples veces el mismo audio  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalPistasMusica o totalSFX incrementan con cada llamada
- [ ] historial registra cada reproducción por separado
- [ ] Mismo nombrePista puede reproducirse múltiples veces

## Historia 18: Nombre de Pista Inexistente
**Título:** Como sistema, manejo de nombre de pista vacío o nulo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si nombrePista está vacío o nulo, manejar gracefully
- [ ] No causar error en totalPistasMusica/totalSFX increment
- [ ] Usar nombre por defecto o saltar el registro

## Historia 19: Integración con Progresión
**Título:** Como jugador, audio integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalPistasMusica y totalSFX contribuyen al progreso general
- [ ] Niveles más altos pueden aumentar metas (pistasMusicaMeta, sfxMeta)
- [ ] No hay conflicto entre audio y progresión

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 23 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH23Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (50/30/20)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter23_AudioCompleto.cs