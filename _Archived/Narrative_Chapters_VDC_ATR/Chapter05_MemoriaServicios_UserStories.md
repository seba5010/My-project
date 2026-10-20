# Historias de Usuario - VDC-ATR-005: Capítulo 05 - Memoria Servicios

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 05 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, memoriaTotal, memoriaActual, frenesiActivo se cargan del save
- [ ] ch05Unlocked se carga correctamente (false por defecto)
- [ ] Configuración de temporizadores y estados iniciales
- [ ] Debug log: "[Chapter05_MemoriaServicios] Capítulo 5 inicializado"
- [ ] Verificación de progreso CheckCH05Progress() después de inicializar

## Historia 2: Activar Modo Frenesí
**Título:** Como jugador, puedo activar modo frenesí (Memoria Servicios)  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Se puede activar frenesiActivo = true mediante evento o botón
- [ ] Mientras frenesiActivo=true, velocidad de cocción aumenta
- [ ] Se aplican multiplicadores de tiempo reducidos
- [ ] Se verifica condición de desbloqueo CheckCH05Progress()

## Historia 3: Desactivar Modo Frenesí
**Título:** Como jugador, puedo desactivar modo frenesí  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] frenesiActivo se pone en false cuando termina el temporizador
- [ ] Velocidad de cocción regresa a normal
- [ ] Se guarda el tiempo que duró el frenesí
- [ ] Progress CheckCH05Progress() se verifica después

## Historia 4: Progreso de Memoria
**Título:** Como jugador, llevo la cuenta del progreso de memoria/servicios  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] memoriaActual++ cuando se completan tareas durante frenesí
- [ ] memoriaTotal es la meta a alcanzar
- [ ] Porcentaje de progreso = (memoriaActual / memoriaTotal) * 100
- [ ] Se clampea entre 0 y 100

## Historia 5: Desbloqueo del Capítulo 05
**Título:** Como jugador, sé cuándo el Capítulo 05 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch05Unlocked se pone en true cuando memoriaActual >= memoriaTotal
- [ ] save.ch05Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH05", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH05Progress()

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de memoria  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, memoriaTotal = save.memoriaTotal ?? valorMetaDefault
- [ ] memoriaActual = save.memoriaActual ?? 0
- [ ] frenesiActivo = save.frenesiActivo ?? false
- [ ] ch05Unlocked = save.ch05Unlocked ?? false
- [ ] Los valores se restauran correctamente

## Historia 7: Temporizadores de Frenesí
**Título:** Como jugador, los temporizadores de frenesí funcionan correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Temporizador cuenta hacia abajo desde memoriaTotal o tiempo configurado
- [ ] Cuando tiempo <= 0, frenesiActivo = false automáticamente
- [ ] Display de tiempo restante en UI si está implementado
- [ ] Time.time o Time.deltaTime usado correctamente

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: Estado Frenesí
**Título:** Como jugador, sé si el modo frenesí está activo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] frenesiActivo boolean refleja estado actual
- [ ] true = modo frenesí activo, cocción acelerada
- [ ] false = modo normal, cocción normal

## Historia 10: Límite de Memoria
**Título:** Como jugador, hay un límite de memoria/servicios  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] memoriaTotal define la meta máxima
- [ ] Una vez memoriaActual >= memoriaTotal, capítulo se desbloquea
- [ ] No hay límite superior beyond la meta (o sí hay, según diseño)

## Historia 10: Eventos Estáticos
**Título:** Como sistema, GameEvents se suscribe correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos relevantes en Initialize()
- [ ] No hay suscripciones duplicadas
- [ ] OnDestroy desuscribe eventos

## Historia 11: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] frenesiActivo = false o limpieza apropiada
- [ ] Sin memory leaks de eventos

## Historia 12: Progreso Ponderado CH05
**Título:** Como jugador, el progreso CH05 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en memoriaActual, memoriaTotal, frenesiActivo
- [ ] Fórmula ponderada consistente con patrón universal (50% progreso + 30% frenesí + 20% otros)

## Historia 12: Tareas Durante Frenesí
**Título:** Como jugador, qué tareas cuentan durante frenesí  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Completar recetas cuenta como +1 memoriaActual
- [ ] Servir clientes cuenta como +1 memoriaActual
- [ ] Limpiar ingredientes cuenta como +1 memoriaActual
- [ ] Todas las acciones principales incrementan memoria

## Historia 13: Multiplicador de Velocidad
**Título:** Como jugador, el multiplicador de velocidad durante frenesí es correcto  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Durante frenesiActivo, tiempos de cocción se reducen X%
- [ ] El multiplicador está definido en configuración
- [ ] Después de frenesí, tiempos regresan a normal

## Historia 14: Meta Personalizable
**Título:** Como desarrollador, puedo configurar memoriaTotal en Inspector  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] memoriaTotal field es editable en Inspector
- [ ] Valor por defecto si no se asigna
- [ ] Puede ser cambiado sin romper save games existentes

## Historia 14: Errores de Temporizador
**Título:** Como sistema, manejo de errores de temporizador  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si temporizador es null, no causa crash
- [ ] Valores negativos se manejan gracefully
- [ ] Debug warning apropiado

## Historia 15: Ingredientes Durante Frenesí
**Título:** Como jugador, los ingredientes se manejan durante frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Comprar ingredientes funciona durante frenesí
- [ ] Cocinar recetas funciona con tiempos reducidos
- [ ] No hay bugs visuales o de gameplay durante frenesí

## Historia 15: Logs de Transición
**Título:** Como jugador, veo logs de transición de frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al activarse frenesí: "[Chapter05] Modo frenesí activado"
- [ ] Al desactivarse: "[Chapter05] Modo frenesí desactivado"
- [ ] Tiempo restante mostrado

## Historia 16: Ingredientes Críticos en Frenesí
**Título:** Como jugador, ingredientes críticos siguen siendo importantes  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] criticalIngredients de capítulo 03 siguen aplicándose
- [ ] Durante frenesí, aún necesitar ingredientes para recetas
- [ ] Velocidad no elimina necesidad de ingredientes

## Historia 16: Interrupción de Frenesí
**Título:** Como jugador, puedo interrumpir frenesí anticipadamente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Si presiono botón o condición, frenesiActivo = false inmediatamente
- [ ] Progreso memoriaActual se conserva
- [ ] No hay penalización por interrumpir

## Historia 17: Clampeo de Progreso
**Título:** Como sistema, GetProgress() clampa correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Mathf.Clamp(currentPoints, 0, 100) usado en GetProgress()
- [ ] Nunca retorna valor < 0 o > 100
- [ ] Casos extremos manejados

## Historia 17: Guardado Automático
**Título:** Como sistema, guardado automático durante transición  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnApplicationPause o similar guarda estado actual
- [ ] Al cargar siguiente sesión, memoriaActual y frenesiActivo se restauran
- [ ] Sin pérdida de progreso frenesí

## Historia 18: Build y Compilación
**Título:** Como desarrollador, el capítulo 05 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter05_MemoriaServicios.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 18: Compatibilidad Móvil
**Título:** Como sistema, funciona en builds móviles  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Temporizadores funcionan en Android/iOS builds
- [ ] No hay dependencias de editor-only
- [ ] Rendimiento aceptable durante frenesí

## Historia 19: Integración con Cocina
**Título:** Como jugador, frenesí integra con sistema de cocina  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cocinar recetas durante frenesí usa sistema normal + multiplicador
- [ ] Ingredientes se consumen normalmente
- [ ] Output de recetas es el mismo, solo más rápido

## Historia 19: Configuración Default
**Título:** Como desarrollador, configuraciones default son razonables  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si no se configura memoriaTotal, usa valor por defecto razonable
- [ ] Si no se configura tiempo frenesí, usa tiempo por defecto
- [ ] No requiere configuración obligatoria para funcionar

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 05 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH05Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter05_MemoriaServicios.cs