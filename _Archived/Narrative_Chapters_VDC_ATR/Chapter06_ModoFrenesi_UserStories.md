# Historias de Usuario - VDC-ATR-006: Capítulo 06 - Modo Frenesí

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 06 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, modoFrenesiActivo, frenesiTemporizador, progresoFrenesi se cargan del save
- [ ] ch06Unlocked se carga correctamente (false por defecto)
- [ ] Estados iniciales: modoFrenesiActivo = false, temporizador en valor máximo
- [ ] Debug log: "[Chapter06_ModoFrenesi] Capítulo 6 inicializado"
- [ ] Verificación de progreso CheckCH06Progress() después de inicializar

## Historia 2: Activar Modo Frenesí
**Título:** Como jugador, puedo activar modo frenesí  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] modoFrenesiActivo se pone en true
- [ ] frenesiTemporizador se reinicia o carga valor configurado
- [ ] Velocidad de todas las acciones aumenta (cocción, movimiento, etc.)
- [ ] Se verifica condición de desbloqueo CheckCH06Progress()

## Historia 3: Desactivar Modo Frenesí
**Título:** Como jugador, modo frenesí se desactiva automáticamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cuando frenesiTemporizador <= 0, modoFrenesiActivo = false automáticamente
- [ ] Velocidad regresa a normal cuando frenesí termina
- [ ] Se guarda el tiempo que duró el frenesí
- [ ] Progress CheckCH06Progress() se verifica después

## Historia 4: Progreso del Modo Frenesí
**Título:** Como jugador, llevo la cuenta del progreso en modo frenesí  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] progresoFrenesi++ cuando se completan acciones durante frenesí
- [ ] frenesiTemporizador cuenta hacia abajo (Time.deltaTime)
- [ ] Porcentaje de progreso = (progresoFrenesi / metaFrenesi) * 100
- [ ] Se clampea entre 0 y 100

## Historia 5: Desbloqueo del Capítulo 06
**Título:** Como jugador, sé cuándo el Capítulo 06 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch06Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch06Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH06", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH06Progress()

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de frenesí  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, modoFrenesiActivo = save.modoFrenesiActivo ?? false
- [ ] frenesiTemporizador = save.frenesiTemporizador ?? valorDefault
- [ ] progresoFrenesi = save.progresoFrenesi ?? 0
- [ ] ch06Unlocked = save.ch06Unlocked ?? false
- [ ] Los valores se restauran correctamente

## Historia 7: Temporizador Countdown
**Título:** Como jugador, el temporizador cuenta correctamente hacia abajo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] frenesiTemporizador -= Time.deltaTime cada frame
- [ ] Cuando tiempo <= 0, modoFrenesiActivo = false
- [ ] Display de tiempo restante en UI si está implementado
- [ ] No permite tiempo negativo (clampeo a 0)

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: Estado Modo Frenesí
**Título:** Como jugador, sé si el modo frenesí está activo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] modoFrenesiActivo boolean refleja estado actual
- [ ] true = modo frenesí activo, velocidad aumentada
- [ ] false = modo normal, velocidad normal

## Historia 9: Tareas que Cuentan en Frenesí
**Título:** Como jugador, qué acciones cuentan para progreso frenesí  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Completar recetas durante frenesí cuenta +1 progresoFrenesi
- [ ] Servir clientes durante frenesí cuenta +1 progresoFrenesi
- [ ] Cualquier acción principal incrementa progresoFrenesi
- [ ] Acciones normales sin frenesí no incrementan o incrementan menos

## Historia 10: Multiplicador de Velocidad
**Título:** Como jugador, el multiplicador de velocidad durante frenesí es correcto  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Durante modoFrenesiActivo, tiempos reducidos X% (ej: 50% más rápido)
- [ ] El multiplicador está definido en configuración
- [ ] Después de frenesí, tiempos regresan a normal (1x)

## Historia 10: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] modoFrenesiActivo = false o limpieza apropiada
- [ ] Sin memory leaks de eventos

## Historia 11: Progreso Ponderado CH06
**Título:** Como jugador, el progreso CH06 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en progresoFrenesi, modoFrenesiActivo, frenesiTemporizador
- [ ] Fórmula ponderada consistente con patrón universal (40% progreso normal + 30% frenesí + 30% tiempo)

## Historia 11: Efectos Visuales Frenesí
**Título:** Como jugador, hay efectos visuales durante frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Indicador visual de que modo frenesí está activo
- [ ] Cambio de color o brillo en UI
- [ ] Efectos de partícula si están implementados

## Historia 12: Temporizador Pausa
**Título:** Como jugador, puedo pausar el temporizador de frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Si juego se pausa, frenesiTemporizador se detiene
- [ ] Al reanudar, cuenta continúa desde donde se detuvo
- [ ] No hay pérdida de tiempo al pausar

## Historia 12: Efectos en Cocina
**Título:** Como jugador, frenesí afecta sistema de cocina  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cocinar recetas durante frenesí usa tiempo reducido
- [ ] Ingredientes se consumen normalmente
- [ ] Output de recetas es el mismo, solo más rápido
- [ ] No rompe recetas en progreso

## Historia 13: Múltiples Frenesíes
**Título:** Como jugador, puedo activar frenesí múltiples veces  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Después de que un frenesí termina, puedo activar otro
- [ ] Cada frenesí tiene su propio temporizador independiente
- [ ] progresoFrenesi se reinicia o se acumula según diseño

## Historia 13: Efecto en Clientes
**Título:** Como jugador, frenesí afecta comportamiento de clientes  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Clientes pueden tener paciencia reducida durante frenesí
- [ ] O paciencia normal, pero servicio es más rápido
- [ ] No hay comportamiento inesperado

## Historia 14: Temporizador Default
**Título:** Como desarrollador, temporizador default es razonable  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si no se configura frenesiTemporizador, usa valor por defecto
- [ ] Valor por defecto permite suficiente tiempo para acciones significativas
- [ ] Configurable en Inspector

## Historia 14: Manejo de Temporizador Null
**Título:** Como sistema, manejo de temporizador null  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si frenesiTemporizador es null, no causa crash
- [ ] Toma valor por defecto y continúa
- [ ] Debug warning apropiado

## Historia 15: Ingredientes en Frenesí
**Título:** Como jugador, ingredientes se manejan durante frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Comprar ingredientes funciona durante frenesí
- [ ] Cocinar recetas funciona con tiempos reducidos
- [ ] No hay bugs de ingredientes desapareciendo o duplicándose

## Historia 15: Logs de Transición
**Título:** Como jugador, veo logs de transición de frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al activarse frenesí: "[Chapter06] Modo frenesí activado"
- [ ] Al desactivarse: "[Chapter06] Modo frenesí desactivado"
- [ ] Tiempo restante mostrado en logs

## Historia 16: Build y Compilación
**Título:** Como desarrollador, el capítulo 06 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter06_ModoFrenesi.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 16: Compatibilidad Móvil
**Título:** Como sistema, funciona en builds móviles  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Temporizadores funcionan en Android/iOS builds
- [ ] No hay dependencias de editor-only
- [ ] Rendimiento aceptable durante frenesí

## Historia 17: Integración con Cocina y Clientes
**Título:** Como jugador, frenesí integra con sistemas de cocina y clientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cocinar recetas durante frenesí integra con CookingStation
- [ ] Servir clientes durante frenesí integra con CustomerController
- [ ] Ambos sistemas respetan multiplicador de velocidad

## Historia 17: Configuración Default Completa
**Título:** Como desarrollador, configuraciones default son completas  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si no se configuran campos, usan valores por defecto razonables
- [ ] Juego funcional sin configuración obligatoria en Inspector
- [ ] Save games se crean correctamente con defaults

## Historia 17: Validación Cruzada
**Título:** Como desarrollador, capítulo 06 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH06Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter06_ModoFrenesi.cs