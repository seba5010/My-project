# Historias de Usuario - VDC-ATR-016: Capítulo 16 - Mini-juegos Opcionales

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 16 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalMiniJuegosJugados, totalMiniJuegosGanados, miniJuegosDisponibles se cargan del save
- [ ] ch16Unlocked se carga correctamente (false por defecto)
- [ ] Debug log: "[Chapter16_MiniJuegosOpcionales] Capítulo 16 inicializado"
- [ ] Suscripción y configuración inicial en Initialize()
- [ ] Verificación de progreso CheckCH16Progress() después de inicializar

## Historia 2: Jugar Mini-juego
**Título:** Como jugador, puedo jugar un mini-juego por su nombre  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método JugarMiniJuego(nombreMiniJuego) busca el juego en miniJuegosDisponibles
- [ ] Si encuentra el juego, simula el resultado (Random.value > 0.5 placeholder)
- [ ] Si gana: totalMiniJuegosJugados++, totalMiniJuegosGanados++, juego.desbloqueado = true
- [ ] Si pierde: totalMiniJuegosJugados++ (aún cuenta como jugado)
- [ ] CheckCH16Progress() se verifica después de jugar

## Historia 3: Mini-juego de Timing
**Título:** Como jugador, puedo jugar el mini-juego de Timing de Fuego  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] nombreMiniJuego = "Timing de Fuego" encontrado en lista
- [ ] Tipo: DefinicionMiniJuego.TipoMiniJuego.Timing
- [ ] Descripción: "Detener el temporizador en la zona verde"
- [ ] puntuacionRequerida = 3, recompensaOro = 50, recompensaXP = 25
- [ ] Al ganar, desbloqueado = true y puntuacionActual = puntuacionRequerida

## Historia 4: Mini-juego de Memoria
**Título:** Como jugador, puedo jugar el mini-juego de Memoria  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] nombreMiniJuego = "Memoria de Ingredientes" encontrado en lista
- [ ] Tipo: DefinicionMiniJuego.TipoMiniJuego.Memoria
- [ ] Descripción: "Recuerda la secuencia de ingredientes"
- [ ] puntuacionRequerida = 3, recompensaOro = 75, recompensaXP = 35

## Historia 5: Mini-juego de Puzzle
**Título:** Como jugador, puedo jugar el mini-juego de Puzzle  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] nombreMiniJuego = "Puzzle de Platos" encontrado en lista
- [ ] Tipo: DefinicionMiniJuego.TipoMiniJuego.Puzzle
- [ ] Descripción: "Completa el puzzle de la receta"
- [ ] puntuacionRequerida = 3, recompensaOro = 100, recompensaXP = 50

## Historia 6: Mini-juego de Cocina Rápida
**Título:** Como jugador, puedo jugar el mini-juego de Cocina Rápida  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] nombreMiniJuego = "Cocina Rápida" encontrado en lista
- [ ] Tipo: DefinicionMiniJuego.TipoMiniJuego.CocinaRapida
- [ ] Descripción: "Prepara el plato antes de que se queme"
- [ ] puntuacionRequerida = 3, recompensaOro = 125, recompensaXP = 60

## Historia 7: Desbloqueo del Capítulo 16
**Título:** Como jugador, sé cuándo el Capítulo 16 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch16Unlocked se pone en true cuando totalMiniJuegosGanados >= totalMiniJuegosMeta (10)
- [ ] save.ch16Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH16", "Mini-juegos Opcionales") se dispara
- [ ] Condición: totalMiniJuegosGanados >= totalMiniJuegosMeta y !ch16Unlocked

## Historia 8: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de mini-juegos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalMiniJuegosJugados = save.totalMiniJuegosJugados ?? 0
- [ ] totalMiniJuegosGanados = save.totalMiniJuegosGanados ?? 0
- [ ] miniJuegosDisponibles = save.miniJuegosDisponibles ?? nuevo List<DefinicionMiniJuego>()
- [ ] ch16Unlocked = save.ch16Unlocked ?? false
- [ ] Lista de mini-juegos y progreso se restaura correctamente

## Historia 9: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 10: Eventos de Inicialización
**Título:** Como sistema, Initialize() configura mini-juegos por defecto si están vacíos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si miniJuegosDisponibles.Count == 0, se llama InicializarMiniJuegosPorDefecto()
- [ ] Se añaden 4 mini-juegos por defecto: Timing, Memoria, Puzzle, CocinaRapida
- [ ] Cada uno tiene nombre, descripción, tipo, puntuacionRequerida, recompensaOro, recompensaXP

## Historia 11: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (puede que no haya eventos para desuscribir ya que es singleton)
- [ ] totalMiniJuegosJugados, totalMiniJuegosGanados limpieza
- [ ] Sin memory leaks de datos

## Historia 12: Progreso Ponderado CH16
**Título:** Como jugador, el progreso CH16 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en totalMiniJuegosGanados, totalMiniJuegosJugados, tasa de éxito
- [ ] Fórmula: mini-juegos ganados (60%) + jugados (25%) + tasa éxito (15%)
- [ ] Consistente con patrón universal de capítulos

## Historia 13: Build y Compilación
**Título:** Como desarrollador, el capítulo 16 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter16_MiniJuegosOpcionales.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 14: Integración con Economía
**Título:** Como jugador, ganar mini-juegos otorga oro en EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cuando se gana un mini-juego, economyManager.AddCoins(recompensaOro) se llama
- [ ] Oro agregado en formato CLP ($XX pesos)
- [ ] Formato consistente con ChileanCurrency.Format()

## Historia 15: Integración con Progresión
**Título:** Como jugador, mini-juegos integran con sistema de nivelación  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Ganar mini-juegos otorga experiencia extra hacia nivel
- [ ] totalMiniJuegosGanados contribuye a progresión general
- [ ] No hay conflicto entre sistema de mini-juegos y progresión de niveles

## Historia 16: Validación de Mini-juego
**Título:** Como sistema, validación de nombre de mini-juego  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Si nombreMiniJuego no encontrado en miniJuegosDisponibles, muestra warning
- [ ] Retorna false y no incrementa contadores
- [ ] Debug.LogWarning: "Mini-juego no encontrado: {nombreMiniJuego}"

## Historia 17: Tasa de Éxito
**Título:** Como jugador, la tasa de éxito se refleja en el progreso  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalMiniJuegosJugados cuenta todos los intentos (ganados y perdidos)
- [ ] totalMiniJuegosGanados solo cuenta los exitosos
- [ ] La tasa = totalMiniJuegosGanados / totalMiniJuegosJugados se refleja en GetProgress()

## Historia 18: Número de Mini-juegos Meta
**Título:** Como jugador, el número total de mini-juegos meta es configurable  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalMiniJuegosMeta es configurable (default: 10)
- [ ] Puede ajustarse a 5, 10, 15 o 20 según balanceo deseado
- [ ] El progreso se adapta automáticamente al número meta

## Historia 19: Integración con Misiones
**Título:** Como jugador, mini-juegos integran con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Misiones pueden requerir ganar cierto número de mini-juegos
- [ ] Progreso de misión contribuye a completado general
- [ ] Desbloqueo de misiones depende de mini-juegos ganados

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 16 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH16Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (60/25/15)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter16_MiniJuegosOpcionales.cs