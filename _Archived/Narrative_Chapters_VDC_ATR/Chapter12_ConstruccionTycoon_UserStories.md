# Historias de Usuario - VDC-ATR-012: Capítulo 12 - Construcción Tycoon

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 12 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, edificiosConstruidos, edificiosPlanificados, gridOcupada se cargan del save
- [ ] ch12Unlocked se carga correctamente (false por defecto)
- [ ] GridManager state se restaura correctamente
- [ ] Debug log: "[Chapter12_ConstruccionTycoon] Capítulo 12 inicializado"
- [ ] Verificación de progreso CheckCH12Progress() después de inicializar

## Historia 2: Colocar Edificio
**Título:** Como jugador, puedo colocar un edificio en la grilla  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Selección de edificio desde UI o menú de construcción
- [ ] Validación de espacio disponible en grilla
- [ ] Verificación de recursos suficientes (oro, materiales)
- [ ] Posicionamiento en casillas adyacentes libres
- [ ] buildingsCount++ y gridOcupada actualizada

## Historia 3: Remover Edificio
**Título:** Como jugador, puedo remover un edificio colocado  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Selección del edificio a remover
- [ ] Recursos reembolsados parcialmente (50-80% costo original)
- [ ] gridOcupada liberada (casillas vuelven a libres)
- [ ] edificiosConstruidos-- o movimiento a lista de planificados
- [ ] No remover edificios requeridos para desbloqueos

## Historia 4: Ver Estado Edificio
**Título:** Como jugador, puedo ver estado de un edificio  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Obtener detalles: edificioID, tipo, posición grilla, costo, tiempo construcción
- [ ] Estado actual: "planificado", "construyendo", "completo", "removido"
- [ ] Progreso construcción: porcentaje 0-100
- [ ] Tiempo restante si está en construcción

## Historia 5: Sistema de Construcción por Fases
**Título:** Como jugador, edificios se construyen en fases  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cada edificio tiene 3-4 fases de construcción
- [ ] Fase 1: cimentación (0-33%)
- [ ] Fase 2: estructura (34-66%)
- [ ] Fase 3: acabados (67-100%)
- [ ] Visuales actualizados en cada fase
- [ ] Tiempo por fase configurado

## Historia 5: Prioridad de Construcción
**Título:** Como jugador, hay prioridad en qué edificio construir primero  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Algunos edificios son "alta prioridad" (desbloquean nuevas funcionalidades)
- [ ] UI muestra prioridad: "Recomendado", "Opcional", "Luxury"
- [ ] Si recursos limitados, se construyen prioridad alta primero

## Historia 6: Desbloqueo del Capítulo 12
**Título:** Como jugador, sé cuándo el Capítulo 12 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch12Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch12Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH12", "Nuevo edificio desbloqueado") se dispara
- [ ] Condición de desbloqueo verificada en CheckCH12Progress()

## Historia 7: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de construcción  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, edificiosConstruidos = save.edificiosConstruidos ?? 0
- [ ] edificiosPlanificados = save.edificiosPlanificados ?? 0
- [ ] gridOcupada = save.gridOcupada ?? nuevo bool[gridSize]
- [ ] ch12Unlocked = save.ch12Unlocked ?? false
- [ ] Posiciones de edificios se restauran correctamente

## Historia 7: IDs de Edificio
**Título:** Como jugador, IDs de edificio son únicos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cada edificio tiene ID único (no se repiten)
- [ ] Formato consistente: "edificio_" + número o GUID + posición
- [ ] IDs no se pierden al guardar y cargar

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de Construcción
**Título:** Como sistema, GameEvents se suscribe a eventos de construcción  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de construcción en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] edificiosConstruidos, gridOcupada limpieza
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH12
**Título:** Como jugador, el progreso CH12 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en edificiosConstruidos, edificiosTotalesObjetivo, gridOcupada %
- [ ] Fórmula ponderada: 40% edificios + 30% grid occupancy + 30% completado objetivo
- [ ] Consistente con patrón universal de capítulos

## Historia 11: Tipos de Edificio
**Título:** Como jugador, hay diferentes tipos de edificios  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Tipos: "cocina", "almacén", "mesa", "silla", "baño", "decoración"
- [ ] Cada tipo tiene tamaño en grilla diferente (1x1, 2x2, 3x2, etc.)
- [ ] Algunos tipos dan bonificaciones (oro por hora, XP por visita)
- [ ] UI distingue tipos por icono y color

## Historia 11: Validación de Espacio
**Título:** Como sistema, validación de espacio en grilla  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] No se pueden colocar edificios que excedan límites de grilla
- [ ] No se pueden solapar edificios existentes
- [ ] UI muestra advertencia "espacio insuficiente" si no caben
- [ ] Posiciones fantasmas mostradas antes de colocar

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 12 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter12_ConstruccionTycoon.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 12: Integración con Economía
**Título:** Como jugador, construcción integra con economía  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Colocar edificio cuesta oro/materiales definidos
- [ ] Recursos descontados de EconomyManager.Coins al construir
- [ ] No se puede construir si fondos insuficientes
- [ ] Reembolso parcial si se remueve edificio

## Historia 12: Integración con Misiones
**Título:** Como jugador, construcción integra con misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones requieren construir ciertos edificios
- [ ] Progreso de misión contribuye a completado general
- [ ] Desbloqueo de misiones depende de edificios construidos

## Historia 13: Validación de Recursos
**Título:** Como sistema, validación de recursos para construcción  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Costo de edificio verificado antes de colocar
- [ ] Fondos suficientes en EconomyManager verificados
- [ ] Materiales del inventario verificados
- [ ] UI muestra desglose de costo antes de construir

## Historia 13: Integración con Farming
**Título:** Como jugador, construcción integra con farming  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Algunos edificios requieren ingredientes del farming
- [ ] Producción de farming puede abastecer edificios
- [ ] Sin farming, edificios funcionan con recursos base

## Historia 14: Eventos Especiales de Construcción
**Título:** Como jugador, eventos especiales durante construcción  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Descuentos temporales en costos de construcción
- [ ] Eventos de "materiales de regalo"
- [ ] Oportunidades de construcción "express" (más rápido)

## Historia 14: Integración con UI Construcción
**Título:** Como jugador, UI de construcción es intuitiva  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Menú de construcción muestra edificios disponibles
- [ ] Costo y requisitos mostrados antes de colocar
- [ ] Posiciones resaltadas en grilla al seleccionar edificio
- [ ] Botón "construir" deshabilitado si condiciones no met

## Historia 15: Validación Cruzada
**Título:** Como desarrollador, capítulo 12 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH12Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter12_ConstruccionTycoon.cs