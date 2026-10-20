# Historias de Usuario - VDC-ATR-013: Capítulo 13 - Sistema Calidad

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 13 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, calidadActual, puntuacionCalidad, metasCalidad se cargan del save
- [ ] ch13Unlocked se carga correctamente (false por defecto)
- [ ] Sistema de calificación de platos cargado
- [ ] Debug log: "[Chapter13_SistemaCalidad] Capítulo 13 inicializado"
- [ ] Verificación de progreso CheckCH13Progress() después de inicializar

## Historia 2: Evaluar Plato
**Título:** Como jugador, puedo evaluar la calidad de un plato  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Plato cocinado se evalúa contra receta esperada
- [ ] Coincidencia de ingredientes: todos los ingredientes deben estar presentes
- [ ] Proporciones de ingredientes verificadas
- [ ] Técnicas de cocción verificadas (tiempo, temperatura)
- [ ] Se asigna puntuación 0-100 basada en precisión

## Historia 3: Niveles de Calidad
**Título:** Como jugador, los platos reciben clasificación de calidad  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Puntuación >= 90: "Excelente" / "Estrella Dorada"
- [ ] Puntuación >= 75 y < 90: "Muy Bueno"
- [ ] Puntuación >= 50 y < 75: "Aceptable"
- [ ] Puntuación < 50: "Pobre" / "Rechazado"
- [ ] Efectos diferentes según clasificación (oro, reputación, satisfacción cliente)

## Historia 4: Retroalimentación al Jugador
**Título:** Como jugador, recibo retroalimentación detallada de calidad  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Mensaje específico qué hizo el plato bien/mal
- [ ] Ejemplos: "Demasiado sal", "Tiempo perfecto", "Ingrediente faltante"
- [ ] Sugerencias para mejorar próxima vez
- [ ] Visual indicator (estrellas, color) en plato servido

## Historia 5: Historial de Calidad
**Título:** Como jugador, puedo ver historial de calidad de platos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Lista de últimas 10-20 evaluaciones de calidad guardadas
- [ ] Cada entrada: plato, puntuación, clasificación, fecha
- [ ] Promedio de calidad calculado y mostrado
- [ ] Tendencias identificadas (mejorando, empeorando, estable)

## Historia 6: Desbloqueo del Capítulo 13
**Título:** Como jugador, sé cuándo el Capítulo 13 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch13Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch13Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH13", "Sistema Calidad desbloqueado") se dispara
- [ ] Condición de desbloqueo verificada en CheckCH13Progress()

## Historia 7: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de calidad  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, calidadActual = save.calidadActual ?? 0
- [ ] puntuacionCalidad = save.puntuacionCalidad ?? 0
- [ ] metasCalidad = save.metasCalidad ?? nuevo List<MetaCalidad>()
- [ ] ch13Unlocked = save.ch13Unlocked ?? false
- [ ] Historial de calidad se restaura correctamente

## Historia 7: Configuración de Metas
**Título:** Como jugador, puedo configurar metas de calidad  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Metas definibles por el jugador (ej: "3 platos Excelentes esta semana")
- [ ] Progreso hacia meta se lleva la cuenta
- [ ] Notificación cuando se alcanza meta
- [ ] Meta se guarda en save file

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de Calidad
**Título:** Como sistema, GameEvents se suscribe a eventos de calidad  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de calidad en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] calidadActual, puntuacionCalidad limpieza
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH13
**Título:** Como jugador, el progreso CH13 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en calidadActual, metas cumplidas, platos evaluados total
- [ ] Fórmula: (platosExcelentes / platosTotalesEvaluados) * 100, clampeado 0-100
- [ ] Consistente con patrón universal de capítulos

## Historia 11: Platos Especiales
**Título:** Como jugador, platos especiales tienen evaluación distinta  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Platos "del día" o "del chef" tienen criterios de evaluación especiales
- [ ] Recetas secretas tienen evaluación oculta hasta descubiertas
- [ ] Platos combinados (combinación de ingredientes) evaluados de forma única

## Historia 11: Clientes Exigentes
**Título:** Como jugador, algunos clientes son más exigentes  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Clientes VIP tienen estándares de calidad más altos
- [ ] Para clientes VIP, "Aceptable" no es suficiente
- [ ] Propinas mayores para platos "Excelente" con clientes VIP

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 13 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter13_SistemaCalidad.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Cocina
**Título:** Como jugador, sistema calidad integra con cocina  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al terminar de cocinar, plato se evalúa automáticamente
- [ ] Temporizador de cocina detiene y dispara evaluación
- [ ] Resultados de calidad afectan tiempo de servicio siguiente

## Historia 12: Integración con Inventario
**Título:** Como jugador, sistema calidad integra con inventario  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Ingredientes de mala calidad afectan puntuación final
- [ ] Ingredientes frescos otorgan bonificación a calidad
- [ ] Ingredientes caducados reducen puntuación drásticamente

## Historia 13: Validación de Recetas
**Título:** Como sistema, validación de recetas en evaluación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Receta referenciada debe existir en RecipeManager
- [ ] Recetas incompletas o nulas se manejan gracefully
- [ ] No hay referencias a recetas que no están definidas

## Historia 13: Integración con Misiones
**Título:** Como jugador, calidad integra con misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones requieren cierto número de platos "Excelente"
- [ ] Progreso de misión de calidad se lleva aparte
- [ ] Fallo de misión si calidad promedio muy bajo

## Historia 13: Eventos de Calidad Especiales
**Título:** Como jugador, eventos especiales de calidad  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Días de "Doble Puntuación" de calidad
- [ ] Eventos "Desafío del Chef" con metas especiales
- [ ] Rankings temporales de calidad más alta

## Historia 14: Validación Cruzada
**Título:** Como desarrollador, capítulo 13 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH13Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter13_SistemaCalidad.cs

## Historia 14: Integración con Economy
**Título:** Como jugador, calidad integra con economía  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Platos "Excelente" otorgan bonificación de oro extra
- [ ] Platos "Pobre" pueden deducir una pequeña cantidad de oro
- [ ] Sistema de propinas basado en calificación del cliente

## Historia 15: Integración con Progresión
**Título:** Como jugador, calidad integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Platos "Excelente" otorgan experiencia extra hacia nivel
- [ ] Mantenimiento de alta calidad requerida para niveles altos
- [ ] Relación calidad-XP balanceada para progresión suave