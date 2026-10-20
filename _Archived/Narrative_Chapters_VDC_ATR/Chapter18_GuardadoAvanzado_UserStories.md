# Historias de Usuario - VDC-ATR-018: Capítulo 18 - Guardado Avanzado y Backup

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 18 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalPartidasGuardadas, ultimaRanuraUsada, historialGuardados, usarCompresion se cargan del save
- [ ] ch18Unlocked se carga correctamente (false por defecto)
- [ ] Debug log: "[Chapter18_GuardadoAvanzado] Capítulo 18 inicializado"
- [ ] Si historialGuardados.Count == 0, no hay nada que inicializar (se crea con los guardados)
- [ ] Verificación de progreso CheckCH18Progress() después de inicializar

## Historia 2: Guardar Juego
**Título:** Como jugador, puedo guardar el juego en una ranura  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método GuardarJuego(nombreRanura) ejecutado con nombreRanura 1-3
- [ ] Si nombreRanura < 1 o > 3, retorna false y muestra error: "Ranura de guardado inválida"
- [ ] ultimaRanuraUsada = nombreRanura se actualiza
- [ ] totalPartidasGuardadas++ después de cada guardado exitoso
- [ ] DatosGuardadoHistorial creado con: fechaGuardado, tamañoArchivoKB, exitoso, nombreRanura
- [ ] historialGuardados.Add(datosGuardado)
- [ ] historialGuardados limitado a últimos 10 guardados (RemoveAt(0) si > 10)
- [ ] GuardarEnSistemaReal(nombreRanura) llamado para guardar datos reales
- [ ] Actualizar save con nuevos valores totales

## Historia 3: Tamaño de Archivo
**Título:** Como jugador, puedo ver el tamaño aproximado del archivo de guardado  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método CalcularTamañoArchivo() retorna tamaño en KB estimado
- [ ] Fórmula: Mathf.RoundToInt(50 + (totalPartidasGuardadas * 5f))
- [ ] Tamaño base: 50KB + 5KB por cada partida guardada
- [ ] Retorna entero positivo siempre

## Historia 4: Sistema de Guardado Real
**Título:** Como sistema, GuardarEnSistemaReal guarda los datos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método GuardarEnSistemaReal(nombreRanura) llamado durante GuardarJuego
- [ ] En implementación completa, guardaría los datos del juego en la ranura especificada
- [ ] Debug.Log: "[Chapter18_GuardadoAvanzado] Guardado en ranura {nombreRanura}"
- [ ] Placeholder en implementación actual, listo para expansión

## Historia 5: Cargar Juego
**Título:** Como jugador, puedo cargar un juego guardado  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método CargarJuego(nombreRanura) ejecutado con nombreRanura 1-3
- [ ] Si nombreRanura < 1 o > 3, retorna false y muestra error: "Ranura de carga inválida"
- [ ] CargarDelSistemaReal(nombreRanura) llamado para cargar datos reales
- [ ] Actualizar historial: save.ch18Unlocked = ch18Unlocked
- [ ] CheckCH18Progress() se verifica después de cargar

## Historia 6: Sistema de Carga Real
**Título:** Como sistema, CargarDelSistemaReal carga los datos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Método CargarDelSistemaReal(nombreRanura) llamado durante CargarJuego
- [ ] En implementación completa, cargaría los datos del juego desde la ranura especificada
- [ ] Debug.Log: "[Chapter18_GuardadoAvanzado] Cargando ranura {nombreRanura}"
- [ ] Placeholder en implementación actual, listo para expansión

## Historia 7: Historial de Guardados
**Título:** Como jugador, puedo ver el historial de guardados recientes  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] historialGuardados mantiene registro de los últimos 10 guardados
- [ ] Cada entrada tiene: fechaGuardado, tamañoArchivoKB, exitoso, nombreRanura
- [ ] Las fechas formateadas como "dd/MM/yyyy HH:mm:ss"
- [ ] Los guardados más recientes aparecen al final de la lista

## Historia 8: Desbloqueo del Capítulo 18
**Título:** Como jugador, sé cuándo el Capítulo 18 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch18Unlocked se pone en true cuando totalPartidasGuardadas >= 5
- [ ] save.ch18Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH18", "Guardado Avanzado") se dispara
- [ ] Condición: totalPartidasGuardadas >= 5 y !ch18Unlocked

## Historia 9: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 10: Eventos de Inicialización
**Título:** Como sistema, Initialize() carga historial si existe  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Carga totalPartidasGuardadas = save.totalPartidasGuardadas ?? 0
- [ ] Carga ultimaRanuraUsada = save.ultimaRanuraUsada ?? 0
- [ ] Carga historialGuardados = save.historialGuardados ?? nuevo List<DatosGuardadoHistorial>()
- [ ] Carga ch18Unlocked = save.ch18Unlocked ?? false
- [ ] Carga usarCompresion = save.usarCompresion ?? true

## Historia 11: Validación de Ranura
**Título:** Como sistema, validación de número de ranura  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GuardarJuego y CargarJuego validan que nombreRanura esté en rango 1-3
- [ ] Si fuera inválido, retorna false inmediatamente sin proceder
- [ ] Error message claro: "Ranura de guardado/carga inválida"

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 18 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter18_GuardadoAvanzado.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 13: Integración con Economía
**Título:** Como jugador, el sistema de guardado respeta el EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalPartidasGuardadas puede afectar el tamaño del archivo de save
- [ ] EconomyManager.Coins se preserva correctamente al cargar y guardar
- [ ] No hay pérdida de moneda al cambiar de ranura de guardado

## Historia 14: Compresión de Archivo
**Título:** Como jugador, opción de compresión de archivo está configurada  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] usarCompresion es booleano configurable (default: true)
- [ ] SaveManager.Instance?.CurrentSave.usarCompresion se lee en Initialize()
- [ ] Si true, los archivos de save se comprimen antes de escribir en disco
- [ ] Si false, los archivos se guardan sin compresión (mayor tamaño, lectura más rápida)

## Historia 15: Número Máximo de Autosaves
**Título:** Como jugador, límite de autosaves está configurado  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] maximoAutosaves es configurable (default: 5)
- [ ] SaveManager controla el número máximo de autosaves automáticas
- [ ] Cuando se excede el límite, los autosaves más antiguos se eliminan

## Historia 16: Formato de Fecha y Hora
**Título:** Como jugador, las fechas de guardado tienen formato consistente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] fechaGuardado formateado como "dd/MM/yyyy HH:mm:ss"
- [ ] Todas las fechas en historialGuardados siguen el mismo formato
- [ ] Formato locale-aware opcional según configuración regional

## Historia 17: Integridad de Datos
**Título:** Como sistema, validación de integridad en carga  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Al cargar, verifica que los datos esenciales no sean nulos
- [ ] Si datos críticos faltan, usa valores por defecto (no crash)
- [ ] totalPartidasGuardadas default: 0, ultimaRanuraUsada default: 0

## Historia 18: Tipo de Dato Historial
**Título:** Como jugador, cada entrada de historial tiene estructura completa  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] DatosGuardadoHistorial tiene todos los campos: fechaGuardado, tamañoArchivoKB, exitoso, nombreRanura
- [ ] Cualquier campo nulo se reemplaza con valor por defecto
- [ ] exitoso default: true si no se especifica

## Historia 19: Integración con Misiones
**Título:** Como jugador, guardados integran con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalPartidasGuardadas contribuye al progreso general de misiones
- [ ] Estado de misiones se preserva al cambiar de ranura de guardado
- [ ] Desbloqueo de misiones depende del número total de partidas guardadas

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 18 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH18Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter18_GuardadoAvanzado.cs