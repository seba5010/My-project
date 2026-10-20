# Historias de Usuario - VDC-ATR-007: Capítulo 07 - Reputación Reseñas

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 07 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, reputacionTotal, reseñasPositivas, reseñasNegativas se cargan del save
- [ ] ch07Unlocked se carga correctamente (false por defecto)
- [ ] Configuración de umbrales de reputación
- [ ] Debug log: "[Chapter07_ReputacionReseñas] Capítulo 7 inicializado"
- [ ] Verificación de progreso CheckCH07Progress() después de inicializar

## Historia 2: Recibir Reseña Positiva
**Título:** Como jugador, recibo reseñas positivas de clientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] reseñasPositivas++ cuando un cliente deja reseña positiva
- [ ] reputacionTotal += valorPositivo (ej: +10 o +5)
- [ ] Se actualiza UI de reputación si está implementada
- [ ] Se verifica condición de desbloqueo CheckCH07Progress()

## Historia 3: Recibir Reseña Negativa
**Título:** Como jugador, recibo reseñas negativas de clientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] reseñasNegativas++ cuando un cliente deja reseña negativa
- [ ] reputacionTotal -= valorNegativo (ej: -5 o -10)
- [ ] reputacionTotal no puede ser menor a 0 (clampeo)
- [ ] Se verifica condición de desbloqueo CheckCH07Progress()

## Historia 4: Umbrales de Reputación
**Título:** Como jugador, sé los umbrales de reputación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Umbrales definidos para niveles de reputación (ej: 50 = "Bueno", 100 = "Excelente")
- [ ] Cada umbral desbloquea recompensas o contenido
- [ ] reputacionTotal se muestra en UI con color según nivel

## Historia 5: Desbloqueo del Capítulo 07
**Título:** Como jugador, sé cuándo el Capítulo 07 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch07Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch07Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH07", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH07Progress()

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de reputación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, reputacionTotal = save.reputacionTotal ?? 0
- [ ] reseñasPositivas = save.reseñasPositivas ?? 0
- [ ] reseñasNegativas = save.reseñasNegativas ?? 0
- [ ] ch07Unlocked = save.ch07Unlocked ?? false
- [ ] Los valores se restauran correctamente

## Historia 7: Clampeo de Reputación
**Título:** Como sistema, reputación no puede ser negativa  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Mathf.Clamp(reputacionTotal, 0, 100) o valor máximo usado
- [ ] reputacionTotal nunca < 0
- [ ] reputacionTotal nunca > valor máximo configurado
- [ ] Debug warning si se intenta bajar de 0

## Historia 7: Rango de Reputación
**Título:** Como jugador, reputación tiene rango visible  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] 0 = "Mala reputación"
- [ ] 25 = "Regular"
- [ ] 50 = "Buena"
- [ ] 75 = "Muy Buena"
- [ ] 100 = "Excelente"
- [ ] Colores diferentes por rango

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: Eventos de Clientes
**Título:** Como sistema, GameEvents se suscribe a eventos de clientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de reseñas en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 10: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] reputacionTotal, reseñasPositivas, reseñasNegativas limpieza
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH07
**Título:** Como jugador, el progreso CH07 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en reputacionTotal, reseñasPositivas, reseñasNegativas
- [ ] Fórmula ponderada consistente con patrón universal (40% reputación + 30% reseñas + 30% otros)

## Historia 9: Calificación de Clientes
**Título:** Como jugador, clientes califican el restaurante  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cada cliente puede dejar reseña después de comer
- [ ] Factores: tiempo de espera, calidad de comida, servicio, precio
- [ ] Reseña aleatoria o basada en parámetros

## Historia 10: Recompensas por Reputación
**Título:** Como jugador, obtengo recompensas por buena reputación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al alcanzar umbrales (25, 50, 75, 100), se otorgan recompensas
- [ ] Recompensas: oro, gemas, ingredientes, descuentos
- [ ] Se notifica al jugador de la recompensa recibida

## Historia 11: Frecuencia de Reseñas
**Título:** Como jugador, con qué frecuencia llegan reseñas  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Cada cliente deja una reseña después de consumir
- [ ] No hay límite de reseñas por sesión
- [ ] Frecuencia configurable o aleatoria

## Historia 11: Factores de Calificación
**Título:** Como jugador, factores afectan calificación de reseña  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Tiempo de espera largo → más probabilidades de reseña negativa
- [ ] Comida de calidad → más probabilidades de reseña positiva
- [ ] Buen servicio → más probabilidades de reseña positiva
- [ ] Precio justo → equilibra calificación

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 07 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter07_ReputacionReseñas.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Clientes
**Título:** Como jugador, sistema de reseñas integra con CustomerController  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Cuando cliente termina de comer, puede dejar reseña
- [ ] System verifica satisfacción del cliente
- [ ] Reseña se agrega a reseñasPositivas/Negativas

## Historia 13: Umbrales Configurables
**Título:** Como desarrollador, umbrales de reputación son configurables  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Los valores umbrales se pueden cambiar en Inspector
- [ ] No requieren código para cambiar umbrales
- [ ] Save games compatibles con nuevos umbrales

## Historia 13: Notificaciones de Reputación
**Título:** Como jugador, veo notificaciones de reputación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al recibir reseña positiva: notificación en pantalla
- [ ] Al recibir reseña negativa: notificación en pantalla
- [ ] Al alcanzar umbral: notificación de recompensa

## Historia 14: Validación Cruzada
**Título:** Como desarrollador, capítulo 07 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH07Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter07_ReputacionReseñas.cs