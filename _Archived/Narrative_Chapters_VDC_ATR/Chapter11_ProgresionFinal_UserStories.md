# Historias de Usuario - VDC-ATR-011: Capítulo 11 - Progresión Final

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 11 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, nivelActual, experienciaActual, experienciaMeta se cargan del save
- [ ] ch11Unlocked se carga correctamente (false por defecto)
- [ ] Curva de progresión nivel-XP configurada
- [ ] Debug log: "[Chapter11_ProgresionFinal] Capítulo 11 inicializado"
- [ ] Verificación de progreso CheckCH11Progress() después de inicializar

## Historia 2: Ganar Experiencia
**Título:** Como jugador, gano experiencia al completar acciones  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] experienciaActual += cantidadXP al completar recetas, servir clientes, etc.
- [ ] experienciaActual no excede experienciaMeta (o se sube de nivel)
- [ ] Subir de nivel: nivelActual++ y experienciaActual se reinicia o reduce
- [ ] Nueva experienciaMeta es mayor para siguiente nivel
- [ ] Se verifica condición de desbloqueo CheckCH11Progress()

## Historia 3: Subir de Nivel
**Título:** Como jugador, subo de nivel cuando tengo suficiente experiencia  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cuando experienciaActual >= experienciaMeta, nivelActual++
- [ ] experienciaActual = experienciaActual - experienciaMeta (o se reinicia a 0)
- [ ] experienciaMeta nueva es mayor para siguiente nivel
- [ ] Se otorgan recompensas por nivel (oro, ingredientes, desbloqueos)
- [ ] ChapterUnlockedEvents.Trigger("CH11", "Nivel {nuevoNivel}") se dispara

## Historia 4: Recompensas por Nivel
**Título:** Como jugador, obtengo recompensas por subir de nivel  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Recompensas definidas por nivel (ej: nivel 1-5: oro, nivel 6-10: ingredientes especiales)
- [ ] Recompensa se otorga una vez por nivel
- [ ] No se otorgan recompensas duplicadas por mismo nivel
- [ ] UI muestra recompensa recibida

## Historia 5: Desbloqueo del Capítulo 11
**Título:** Como jugador, sé cuándo el Capítulo 11 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch11Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch11Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH11", "Progresión Final") se dispara
- [ ] Condición de desbloqueo verificada en CheckCH11Progress()

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de progresión  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, nivelActual = save.nivelActual ?? 1
- [ ] experienciaActual = save.experienciaActual ?? 0
- [ ] experienciaMeta = save.experienciaMeta ?? valorDefaultMeta
- [ ] ch11Unlocked = save.ch11Unlocked ?? false
- [ ] Todos los valores de progresión se restauran correctamente

## Historia 7: Curva de Experiencia
**Título:** Como jugador, la curva de experiencia es progresiva  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] experienciaMeta aumenta para cada nivel (ej: nivel 1: 100 XP, nivel 2: 200 XP, nivel 3: 400 XP)
- [ ] O fórmula: experienciaMeta = base * (1.5 ^ nivel)
- [ ] Progresión suave, no saltos bruscos injustificados
- [ ] Configurable en Inspector o definida en código

## Historia 7: Recompensas por Niveles Específicos
**Título:** Como jugador, hay recompensas en hitos específicos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Niveles 5, 10, 15, 20, 25, 30 tienen recompensas especiales
- [ ] Recompensas pueden ser: oro extra, recetas exclusivas, ingredientes raros
- [ ] Se notifica al jugador al alcanzar hito

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de Progresión
**Título:** Como sistema, GameEvents se suscribe a eventos de progresión  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de nivel/experiencia en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] nivelActual, experienciaActual, experienciaMeta limpieza
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH11
**Título:** Como jugador, el progreso CH11 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en nivelActual, experienciaActual, experienciaMeta
- [ ] Porcentaje = (experienciaActual / experienciaMeta) * 100, clampeado 0-100
- [ ] Fórmula consistente con patrón universal

## Historia 9: Niveles Máximos
**Título:** Como jugador, hay nivel máximo definido  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Nivel máximo configurado (ej: 30, según VDC-ATR tiene 30 capítulos)
- [ ] Al alcanzar nivel máximo, experienciaActual se clampea a experienciaMeta
- [ ] No se puede subir beyond nivel máximo
- [ ] Recompensas máximas desbloqueadas al llegar nivel max

## Historia 10: Multiplicador de XP
**Título:** Como jugador, multiplicadores de XP funcionan  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Eventos especiales dan multiplicador de XP (ej: 2x durante frenesí, evento de fin de semana)
- [ ] experienciaActual *= multiplicador antes de agregar
- [ ] Multiplicador configurable o evento-triggered

## Historia 11: Guardado Automático de Progresión
**Título:** Como sistema, progresión se guarda automáticamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnApplicationPause guarda nivelActual, experienciaActual, experienciaMeta
- [ ] Al cargar, valores se restauran correctamente
- [ ] No hay pérdida de progreso al cerrar juego

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 11 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter11_ProgresionFinal.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Misiones
**Título:** Como jugador, progresión integra con sistema de misiones  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Completar misiones otorga experiencia adicional
- [ ] Progreso de misiones contribuye a nivel general
- [ ] Desbloqueo de misiones depende del nivel actual

## Historia 13: Validación de Rangos
**Título:** Como sistema, validación de rangos de nivel  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] nivelActual nunca < 1
- [ ] nivelActual nunca > nivelMaximo configurado
- [ ] experienciaActual siempre >= 0 y <= experienciaMeta
- [ ] Valores fuera de rango se clampean apropiadamente

## Historia 13: Comparación con Capítulo 05
**Título:** Como desarrollador, diferencia con capítulo 05 (Memoria Servicios)  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Capítulo 05: memoria/servicios temporales con frenesí
- [ ] Capítulo 11: progresión permanente de nivel/experiencia
- [ ] No hay confusión entre los dos sistemas
- [ ] Progreso de cada uno se guarda por separado

## Historia 14: Integración con Económia
**Título:** Como jugador, progresión integra con economía (oro, gemas)  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Subir de nivel otorga oro o gemas como recompensa
- [ ] experienciaActual afecta ingresos pasivos o bonificaciones
- [ ] Economía y progresión son complementarias, no redundantes

## Historia 14: Eventos Especiales de Nivel
**Título:** Como jugador, eventos especiales al alcanzar niveles  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al alcanzar nivel 5, 10, 15, 20, 25, 30: evento especial
- [ ] Desbloqueo de nuevo contenido, recetas, áreas
- [ ] Notificación especial al jugador

## Historia 15: Validación Cruzada
**Título:** Como desarrollador, capítulo 11 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH11Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter11_ProgresionFinal.cs