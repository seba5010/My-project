# Historias de Usuario - VDC-ATR-021: Capítulo 21 - Sistema de Economía Mejorado

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 21 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos economyManager, totalIngresos, totalGastos, ch21Unlocked se cargan del save
- [ ] Debug log: "[Chapter21_SistemaEconomía] Capítulo 21 inicializado"
- [ ] Verificación de progreso CheckCH21Progress() después de inicializar
- [ ] economyManager referenciado correctamente en Inspector o FindObjectOfType

## Historia 2: Ganar Monedas (AddCoins)
**Título:** Como jugador, gano monedas (CLP) completando acciones  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] economyManager.AddCoins(cantidad) llamado con cantidad positiva
- [ ] cantidad en pesos chilenos (CLP)
- [ ] totalIngresos += cantidad después de agregar
- [ ] save.economyData.totalIngresos += cantidad guardado
- [ ] Formato consistente: ChileanCurrency.Format(cantidad) para display
- [ ] Debug.Log: "[Chapter21_SistemaEconomía] Ganaste {cantidad} CLP"
- [ ] CheckCH21Progress() se verifica después de ganar

## Historia 3: Gastar Monedas (SpendCoins)
**Título:** Como jugador, puedo gastar monedas (CLP) en materiales  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] economyManager.SpendCoins(cantidad) llamado con cantidad positiva
- [ ] Verificar si economyManager.Coins >= cantidad antes de gastar
- [ ] Si fondos insuficientes: retornar false, no gastar, mostrar warning
- [ ] Si fondos suficientes: economyManager.Coins -= cantidad
- [ ] totalGastos += cantidad después de gastar exitosamente
- [ ] save.economyData.totalGastos += cantidad guardado
- [ ] Formato consistente: ChileanCurrency.Format(cantidad) para display
- [ ] Debug.Log: "[Chapter21_SistemaEconomía] Gastaste {cantidad} CLP"
- [ ] CheckCH21Progress() se verifica después de gastar

## Historia 4: Formato CLP (ChileanCurrency.Format)
**Título:** Como jugador, las monedas se formatean correctamente en CLP  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ChileanCurrency.Format(cantidad) llamado para display
- [ ] Formato: "$ {cantidad:N0} CLP" (ej. "$ 5.000 CLP")
- [ ] Múltiples miles: "$ 50.000 CLP", "$ 100.000 CLP"
- [ ] Sin formato decimal (N0 = sin decimales)
- [ ] displayText actualizado con formattedText

## Historia 5: Desbloqueo del Capítulo 21
**Título:** Como jugador, sé cuándo el Capítulo 21 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch21Unlocked se pone en true cuando totalIngresos >= 50000 y !ch21Unlocked
- [ ] save.ch21Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH21", "Sistema de Economía") se dispara
- [ ] Condición: totalIngresos >= 50000 CLP y !ch21Unlocked
- [ ] Meta: 50,000 CLP (coincide con configuración original)

## Historia 6: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de economía  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, economyManager.Coins = save.economyData.coins ?? 0
- [ ] totalIngresos = save.economyData.totalIngresos ?? 0
- [ ] totalGastos = save.economyData.totalGastos ?? 0
- [ ] ch21Unlocked = save.ch21Unlocked ?? false
- [ ] save.economyData.totalIngresos, totalGastos restaurados correctamente
- [ ] Todo el estado de economía se restaura correctamente

## Historia 7: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 8: Eventos de Inicialización
**Título:** Como sistema, Initialize() configura economía si está vacía  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si economyManager == null, buscar FindObjectOfType<EconomyManager>()
- [ ] Si aún null, crear EconomyManager nuevo con configuración por defecto
- [ ] Configuración por defecto: coins = 0, totalIngresos = 0, totalGastos = 0

## Historia 9: Build y Compilación
**Título:** Como desarrollador, el capítulo 21 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter21_SistemaEconomía.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 10: Integración con EconomyManager (AddCoins)
**Título:** Como jugador, economía integra con EconomyManager.AddCoins  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] economyManager.AddCoins(cantidad) llamado para todas las fuentes de ingresos
- [ ] Derrotar clientes, completar misiones, vender ingredientes generan ingresos
- [ ] Cada fuente llama economyManager.AddCoins(cantidad) con valor apropiado
- [ ] totalIngresos acumula todas las fuentes

## Historia 11: Integración con EconomyManager (SpendCoins)
**Título:** Como jugador, economía integra con EconomyManager.SpendCoins  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] economyManager.SpendCoins(cantidad) llamado para compras de materiales
- [ ] Comprar ingredientes, equipos, mejoras consumen monedas
- [ ] Fondos insuficientes impiden compra o muestran advertencia
- [ ] totalGastos acumula todas las compras

## Historia 12: Formato CLP Consistente
**Título:** Como jugador, todas las cantidades usan formato CLP consistente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ChileanCurrency.Format() usado en todos los display texts
- [ ] Sin formato mixto (no hay "$ 5.500,50" o formatos extranjeros)
- [ ] Siempre "$ {N0} CLP" patrón consistente
- [ ] displayText, save data, debug logs usan mismo formato

## Historia 13: Integración con Misiones
**Título:** Como jugador, economía integra con sistema de misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Completar misiones otorga recompensas en CLP vía economyManager.AddCoins()
- [ ] Algunas misiones tienen recompensas fijas (ej. 10.000 CLP, 25.000 CLP)
- [ ] totalIngresos contribuye al progreso de desbloqueo de misiones

## Historia 14: Integración con Tutoriales
**Título:** Como jugador, tutorial integra con sistema de economía  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Tutoriales enseñan economía básica (ganar/gastar CLP)
- [ ] tut_07 (Gestiona tu oro y gemas) cubre conceptos fundamentales
- [ ] Completar tutoriales contribuye al totalIngresos indirectamente

## Historia 15: Progreso Ponderado CH21
**Título:** Como jugador, el progreso CH21 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en totalIngresos, totalGastos, ch21Unlocked
- [ ] Fórmula: ingresos (50%) - gastos (25%) - desbloqueo (25%)
- [ ] Consistente con patrón universal de capítulos (50/30/20 adaptado)
- [ ] Progreso suave a medida que aumentan ingresos

## Historia 15: Progreso por Ingresos
**Título:** Como jugador, progreso refleja acumulación de ingresos  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Si totalIngresos >= 50000 CLP, progreso base >= 50%
- [ ] Si totalIngresos >= 100000 CLP, progreso base >= 75%
- [ ] Si totalIngresos >= 200000 CLP, progreso base >= 90%
- [ ] totalGastos reduce progreso (gastos excesivos penalizan)

## Historia 16: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (verificar eventos que desuscribir si aplica)
- [ ] economyManager referencias limpiadas si es necesario
- [ ] totalIngresos, totalGastos, ch21Unlocked limpieza
- [ ] Sin memory leaks de datos económicos

## Historia 16: Estado de Monedas
**Título:** Como jugador, estado de monedas se refleja correctamente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] economyManager.Coins muestra saldo actual en CLP
- [ ] displayText actualizado con ChileanCurrency.Format(Coins)
- [ ] save.economyData.coins restaurado al cargar juego

## Historia 17: Múltiples Transacciones
**Título:** Como jugador, múltiples transacciones se acumulan correctamente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalIngresos acumula todas las AddCoins llamadas
- [ ] totalGastos acumula todas las SpendCoins llamadas exitosas
- [ ] economyManager.Coins refleja saldo neto: totalIngresos - totalGastos (aprox.)
- [ ] Transacciones múltiples no se pierden

## Historia 18: Posición en Grilla (si aplica)
**Título:** Como jugador, economía no depende de posición en grilla  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Sistema puramente basado en monedas, no en posición física
- [ ] No afectado por ocupación de grilla o colocación de muebles
- [ ] Independiente de otros capítulos (CH20, CH19)

## Historia 19: Integración con Progresión
**Título:** Como jugador, economía integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalIngresos contribuye al progreso general del juego
- [ ] Niveles más altos desbloquean más ingresos/misiones
- [ ] No hay conflicto entre economía y progresión

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 21 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH21Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (50/30/20 adaptado)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Integración con EconomyManager usando CLP coins
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter21_SistemaEconomía.cs