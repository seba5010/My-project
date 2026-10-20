# Historias de Usuario - VDC-ATR-008: Capítulo 08 - Reseñas Feedback

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 08 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalReseñas, retroalimentacionPositiva, retroalimentacionNegativa se cargan del save
- [ ] ch08Unlocked se carga correctamente (false por defecto)
- [ ] Configuración de umbrales de retroalimentación
- [ ] Debug log: "[Chapter08_ReseñasFeedback] Capítulo 8 inicializado"
- [ ] Verificación de progreso CheckCH08Progress() después de inicializar

## Historia 2: Enviar Retroalimentación Positiva
**Título:** Como jugador, puedo enviar retroalimentación positiva  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] retroalimentacionPositiva++ cuando se envía feedback positivo
- [ ] totalReseñas++ (total de reseñas incluyendo ambas tipos)
- [ ] Se actualiza progreso y se verifica desbloqueo
- [ ] Debug log apropiado

## Historia 3: Enviar Retroalimentación Negativa
**Título:** Como jugador, puedo enviar retroalimentación negativa  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] retroalimentacionNegativa++ cuando se envía feedback negativo
- [ ] totalReseñas++ (total acumulado)
- [ ] reputación del restaurante puede verse afectada negativamente
- [ ] Se verifica condición de desbloqueo CheckCH08Progress()

## Historia 3: Umbrales de Retroalimentación
**Título:** Como jugador, sé los umbrales de retroalimentación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Umbrales definidos para niveles de retroalimentación (ej: 10 = "Necesita mejorar", 25 = "Bueno", 50 = "Excelente")
- [ ] Cada umbral desbloquea recompensas o contenido
- [ ] totalReseñas se muestra en UI con progreso hacia próximo umbral

## Historia 4: Desbloqueo del Capítulo 08
**Título:** Como jugador, sé cuándo el Capítulo 08 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch08Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch08Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH08", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH08Progress()

## Historia 5: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de retroalimentación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalReseñas = save.totalReseñas ?? 0
- [ ] retroalimentacionPositiva = save.retroalimentacionPositiva ?? 0
- [ ] retroalimentacionNegativa = save.retroalimentacionNegativa ?? 0
- [ ] ch08Unlocked = save.ch08Unlocked ?? false
- [ ] Los valores se restauran correctamente

## Historia 5: Clampeo de Totales
**Título:** Como sistema, totales no pueden ser negativos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Mathf.Clamp(totalReseñas, 0, int.MaxValue) usado apropiadamente
- [ ] totalReseñas nunca < 0
- [ ] retroalimentacionPositiva nunca < 0
- [ ] retroalimentacionNegativa nunca < 0
- [ ] Debug warning si se intenta valores negativos

## Historia 6: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 7: Eventos de Clientes
**Título:** Como sistema, GameEvents se suscribe a eventos de retroalimentación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de reseñas en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 7: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] totalReseñas, retroalimentacionPositiva, retroalimentacionNegativa limpieza
- [ ] Sin memory leaks de eventos

## Historia 8: Progreso Ponderado CH08
**Título:** Como jugador, el progreso CH08 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en totalReseñas, retroalimentacionPositiva, retroalimentacionNegativa
- [ ] Fórmula ponderada consistente con patrón universal (50% total reseñas + 30% positivas + 20% diferencia)

## Historia 9: Calificación Neta
**Título:** Como jugador, veo calificación neta de retroalimentación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] retroalimentacionPositiva - retroalimentacionNegativa = calificación neta
- [ ] Calificación neta puede ser positiva, neutral o negativa
- [ ] UI muestra tanto total como neta

## Historia 8: Respuesta del Jugador
**Título:** Como jugador, respondo a solicitudes de retroalimentación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Después de servir un cliente, se pregunta "¿Deja retroalimentación?"
- [ ] Jugador puede elegir positivo o negativo
- [ ] Si no responde, default puede ser positivo o ninguno

## Historia 9: Integración con Reseñas Capítulo 07
**Título:** Como sistema, integra con capítulo 07 (Reputación)  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] retroalimentacionPositiva/Negativa afecta reputacionTotal de capítulo 07
- [ ] Umbrales de capítulo 08 pueden desbloquear contenido adicional
- [ ] No hay conflictos entre los sistemas
- [ ] Progreso de ambos capítulos se actualiza independientemente

## Historia 10: Build y Compilación
**Título:** Como desarrollador, el capítulo 08 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter08_ReseñasFeedback.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 10: Integración con Satisfacción de Clientes
**Título:** Como jugador, retroalimentación integra con satisfacción general  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Clientes satisfechos dejan más retroalimentación positiva
- [ ] Clientes insatisfechos dejan más retroalimentación negativa
- [ ] Satisfacción basada en: tiempo, comida, servicio, precio

## Historia 11: Frecuencia de Solicitud
**Título:** Como jugador, con qué frecuencia se solicita retroalimentación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Después de cada pedido completado, oportunidad de retroalimentación
- [ ] No hay más de una solicitud por cliente por visita
- [ ] Frecuencia configurable en Inspector

## Historia 11: Sistema de Notificaciones
**Título:** Como jugador, veo notificaciones de retroalimentación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al enviar feedback positivo: notificación "Gracias por tu comentario!"
- [ ] Al enviar feedback negativo: notificación "Lamentamos tu experiencia"
- [ ] Progreso hacia próximo umbral mostrado

## Historia 12: Validación Cruzada
**Título:** Como desarrollador, capítulo 08 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH08Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter08_ReseñasFeedback.cs