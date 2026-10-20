# Historias de Usuario - VDC-ATR-019: Capítulo 19 - Tutorial Onboarding Mejorado

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 19 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalTutorialesCompletados, tutorialActualIndex, pasosTutorialActual, historialTutoriales se cargan del save
- [ ] ch19Unlocked se carga correctamente (false por defecto)
- [ ] Debug log: "[Chapter19_TutorialOnboarding] Capítulo 19 inicializado"
- [ ] Si pasosTutorialActual.Count == 0, se llama InicializarTutorialPorDefecto()
- [ ] Verificación de progreso CheckCH19Progress() después de inicializar

## Historia 2: Paso de Tutorial Click
**Título:** Como jugador, puedo completar un paso de tutorial de tipo Click  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Marcar paso con tipoInteraccion = TipoInteraccion.Click
- [ ] Pasos click: tut_04 (Sirve el plato), tut_05 (Recibe propina), tut_06 (Limpia mesa)
- [ ] MarcarPasoCompletado(nombrePaso) busca paso por ID y marca completado = true
- [ ] totalTutorialesCompletados++ después de marcar
- [ ] Agregar al historial historialTutoriales si no está ya presente
- [ ] Actualizar save con nuevos valores

## Historia 3: Paso de Tutorial Arrastre
**Título:** Como jugador, puedo completar un paso de tutorial de tipo Arrastre  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Marcar paso con tipoInteraccion = TipoInteraccion.Arrastre
- [ ] Paso arrastre: tut_02 (Arrastra ingredientes desde inventario a estación)
- [ ] MarcarPasoCompletado funciona igual que click, pero validar tipo de interacción

## Historia 4: Paso de Tutorial Esperar
**Título:** Como jugador, puedo completar un paso de tutorial de tipo Esperar  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Marcar paso con tipoInteraccion = TipoInteraccion.Esperar
- [ ] Pasos esperar: tut_08 (Sube de nivel), tut_09 (Completa misiones), tut_10 (Explora y diviértete)
- [ ] Estos no requieren interacción activa del jugador

## Historia 5: Paso de Tutorial Ninguno
**Título:** Como jugador, puedo completar pasos de tutorial de tipo Ninguno  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Marcar paso con tipoInteraccion = TipoInteraccion.Ninguno
- [ ] Pasos ninguno: tut_01 (Bienvenido), tut_03 (Cocina el plato), tut_07 (Gestiona oro y gemas), tut_08 (Sube de nivel), tut_09 (Completa misiones), tut_10 (Explora)
- [ ] Se marcan completados automáticamente sin acción del jugador

## Historia 6: Marcar Paso Completado
**Título:** Como sistema, MarcarPasoCompletado funciona correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] var paso = pasosTutorialActual.Find(p => p.pasoID == nombrePaso) busca el paso
- [ ] Si paso != null y !paso.completado, marca paso.completado = true
- [ ] totalTutorialesCompletados++ después de completar
- [ ] Si !historialTutoriales.Contains(nombrePaso), se añade al historial
- [ ] Actualizar save: totalTutorialesCompletados, tutorialActualIndex, pasosTutorialActual, historialTutoriales, ch19Unlocked
- [ ] Debug.Log: "[Chapter19_TutorialOnboarding] Paso completado: {nombrePaso}"
- [ ] CheckCH19Progress() se verifica después de completar

## Historia 7: Avanzar Siguiente Paso
**Título:** Como jugador, puedo avanzar al siguiente paso del tutorial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método AvanzarSiguientePaso() busca el siguiente paso incompleto
- [ ] Para (int i = tutorialActualIndex; i < pasosTutorialActual.Count; i++)
- [ ] Si !pasosTutorialActual[i].completado, tutorialActualIndex = i y retorna
- [ ] Si todos los pasos completados, tutorialActualIndex = pasosTutorialActual.Count
- [ ] CheckCH19Progress() se verifica después de avanzar

## Historia 8: Desbloqueo del Capítulo 19
**Título:** Como jugador, sé cuándo el Capítulo 19 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch19Unlocked se pone en true cuando totalTutorialesCompletados >= 5 y !ch19Unlocked
- [ ] save.ch19Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH19", "Tutorial Onboarding") se dispara
- [ ] Condición: totalTutorialesCompletados >= 5 y !ch19Unlocked

## Historia 9: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de tutorial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalTutorialesCompletados = save.totalTutorialesCompletados ?? 0
- [ ] tutorialActualIndex = save.tutorialActualIndex ?? 0
- [ ] pasosTutorialActual = save.pasosTutorialActual ?? nuevo List<PasoTutorial>()
- [ ] historialTutoriales = save.historialTutoriales ?? nuevo List<string>()
- [ ] ch19Unlocked = save.ch19Unlocked ?? false
- [ ] Todo el estado de tutorial se restaura correctamente

## Historia 10: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 10: Eventos de Inicialización
**Título:** Como sistema, Initialize() configura tutorial por defecto si está vacío  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si pasosTutorialActual.Count == 0, se llama InicializarTutorialPorDefecto()
- [ ] Se crean 10 pasos por defecto (tut_01 a tut_10)
- [ ] Cada paso tiene pasoID, textoMostrar, tipoInteraccion, elementoObjetivo, completado = false

## Historia 11: Validación de Paso Inexistente
**Título:** Como sistema, validación de paso inexistente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] MarcarPasoCompletado con nombrePaso que no existe en pasosTutorialActual
- [ ] paso == null, retorna sin hacer nada (no error)
- [ ] No incrementa totalTutorialesCompletados para pasos inexistentes

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 19 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter19_TutorialOnboarding.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Progresión
**Título:** Como jugador, tutorial integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Completar tutoriales contribuye al totalTutorialesCompletados
- [ ] totalTutorialesCompletados afecta progresión general o desbloqueos
- [ ] No hay conflicto entre tutorial y progresión de niveles

## Historia 13: Integración con Misiones
**Título:** Como jugador, tutorial integra con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Completar tutoriales puede contribuir al progreso de misiones
- [ ] Algunos tutoriales están diseñados para preparar al jugador para mecánicas de misiones
- [ ] Progreso de misión puede depender de tutoriales completados

## Historia 14: Tipo de Interacción
**Título:** Como jugador, los tipos de interacción son variados y claros  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] TipoInteraccion.Click: requiere clic en elemento objetivo
- [ ] TipoInteraccion.Arrastre: requiere arrastrar elemento objetivo
- [ ] TipoInteraccion.Esperar: requiere esperar tiempo o condición
- [ ] TipoInteraccion.Ninguno: se completa automáticamente sin acción

## Historia 14: Historial de Tutoriales
**Título:** Como jugador, el historial mantiene registro de pasos completados  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialTutoriales lista de strings con IDs de pasos completados
- [ ] No hay duplicados en el historial (verifica Contains antes de añadir)
- [ ] El historial se restaura correctamente al cargar juego

## Historia 15: Progreso Ponderado CH19
**Título:** Como jugador, el progreso CH19 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en totalTutorialesCompletados, tutorialActualIndex, historialTutoriales
- [ ] Fórmula: tutoriales completados (50%) + paso actual (30%) + historial (20%)
- [ ] Consistente con patrón universal de capítulos

## Historia 15: Paso Actual Progreso
**Título:** Como jugador, el progreso del paso actual se refleja en el total  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Si pasosTutorialActual.Count > 0, calcula progresoActual = totalTutorialesCompletados / pasosTutorialActual.Count
- [ ] Esto afecta los 30% del progreso del GetProgress()
- [ ] Progreso suave a medida que se completan más pasos

## Historia 16: Integración con Economía
**Título:** Como jugador, tutorial integra con sistema de economía (oro/gemas)  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] tut_07 (Gestiona tu oro y gemas) enseña las bases de EconomyManager
- [ ] Completar este tutorial contribuye al totalTutorialesCompletados
- [ ] Economía básica se refleja en progreso general del juego

## Historia 17: Integración con Misiones Avanzadas
**Título:** Como jugador, tutorial prepara para misiones posteriores  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Los 10 tutoriales cubren todas las mecánicas básicas necesarias para misiones
- [ ] Completar los 10 tutoriales desbloquea acceso a sistema de misiones
- [ ] totalTutorialesCompletados >= 10 puede ser requisito previo para misiones

## Historia 18: Texto de Tutorial
**Título:** Como jugador, los textos de tutorial son claros y instructivos  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Cada paso tiene textoMostrar legible e instructivo
- [ ] tut_01: "Bienvenido a Villa del Chef! Tu objetivo es servir clientes."
- [ ] tut_02: "Arrastra ingredientes desde el inventario a la estación de cocina."
- [ ] tut_03: "Cocina el plato siguiendo la receta."
- [ ] Los textos son localizables mediante key system

## Historia 19: Orden de Tutoriales
**Título:** Como jugador, los tutoriales siguen un orden lógico  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Los 10 pasos siguen orden progresivo: bienvenida → movimiento → cocina → servicio → economía → nivelación → misiones → exploración
- [ ] tutorialActualIndex rastrea qué paso está activo actualmente
- [ ] AvanzarSiguientePaso() avanza en este orden lógico

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 19 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH19Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (50/30/20)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter19_TutorialOnboarding.cs