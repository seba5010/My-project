# Historias de Usuario - VDC-ATR-022: Capítulo 22 - Sistema de Clientes Avanzado

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 22 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, totalClientesAtendidos, clientesPorPersonalidad, tiposPersonalidad, historialClientes, ch22Unlocked se cargan del save
- [ ] Debug log: "[Chapter22_SistemaClientesAvanzado] Capítulo 22 inicializado"
- [ ] Si tiposPersonalidad.Count == 0, se inicializan con 5 tipos por defecto: Impaciente, Normal, Exigente, VIP, Frecuente
- [ ] Verificación de progreso CheckCH22Progress() después de inicializar

## Historia 2: Registrar Cliente Atendido
**Título:** Como sistema, registrar un cliente atendido funciona correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Método RegistrarClienteAtendido(nombreID, personalidad, satisfaccion, propina) ejecutado
- [ ] totalClientesAtendidos++ después de registrar
- [ ] Si personalidad no existe en clientesPorPersonalidad, se añade con count = 0
- [ ] clientesPorPersonalidad[personalidad]++ incrementa contador
- [ ] HistorialCliente creado con: clienteID, personalidad, satisfaccion, propina, tiempoEspera = Time.time, recetaPedida = "receta_" + Random.Range(1, 100), regreso = Random.value > 0.8f
- [ ] historialClientes.Add(historial) añade al historial
- [ ] Si historialClientes.Count > 100, RemoveAt(0) para limitar a últimos 100
- [ ] Actualizar save: totalClientesAtendidos, clientesPorPersonalidad, historialClientes, ch22Unlocked
- [ ] CheckCH22Progress() se llama después de registrar

## Historia 3: Desbloqueo del Capítulo 22
**Título:** Como jugador, sé cuándo el Capítulo 22 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch22Unlocked se pone en true cuando totalClientesAtendidos >= clientesMeta (default 100) y !ch22Unlocked
- [ ] save.ch22Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH22", "Sistema de Clientes Avanzado") se dispara
- [ ] Condición: totalClientesAtendidos >= 100 y !ch22Unlocked

## Historia 4: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de clientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, totalClientesAtendidos = save.totalClientesAtendidos ?? 0
- [ ] clientesPorPersonalidad = save.clientesPorPersonalidad ?? nuevo Dictionary<string, int>()
- [ ] historialClientes = save.historialClientes ?? nuevo List<HistorialCliente>()
- [ ] ch22Unlocked = save.ch22Unlocked ?? false
- [ ] tiposPersonalidad = save.tiposPersonalidad ?? nuevo List<string>()
- [ ] Todo el estado de clientes se restaura correctamente

## Historia 5: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 6: Eventos de Inicialización
**Título:** Como sistema, Initialize() configura tipos de personalidad si están vacíos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si tiposPersonalidad.Count == 0, se inicializan con lista por defecto
- [ ] 5 tipos por defecto: Impaciente, Normal, Exigente, VIP, Frecuente
- [ ] Lista poblada antes de usarse en validaciones o cálculos

## Historia 7: Build y Compilación
**Título:** Como desarrollador, el capítulo 22 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter22_SistemaClientesAvanzado.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 8: Integración con Misiones
**Título:** Como jugador, sistema de clientes integra con misiones  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalClientesAtendidos contribuye al progreso de misión
- [ ] Algunos tipos de personalidad (VIP, Frecuente) tienen requisitos especiales para misiones
- [ ] historialClientes puede ser revisado para objetivos de misión

## Historia 9: Tipo de Personalidad Inexistente
**Título:** Como sistema, validación de tipo de personalidad inexistente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] RegistrarClienteAtendido con personalidad que no está en tiposPersonalidad
- [ ] Aún así, se registra (se añade automáticamente a clientesPorPersonalidad)
- [ ] No causa error o excepción

## Historia 10: Historial de Clientes Limitado
**Título:** Como jugador, el historial de clientes se mantiene limitado  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] historialClientes limitado a últimos 100 clientes
- [ ] Si > 100, RemoveAt(0) remueve el más antiguo
- [ ] Los 100 más recientes siempre están disponibles

## Historia 11: Probabilidad de Regreso
**Título:** Como jugador, la probabilidad de regreso de clientes está implementada  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] regreso = UnityEngine.Random.value > 0.8f (20% de probabilidad)
- [ ] 80% de clientes no regresan, 20% pueden regresar
- [ ] Campo regreso en HistorialCliente refleja esto

## Historia 12: Receta Aleatoria
**Título:** Como sistema, receta pedida es aleatoria  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] recetaPedida = "receta_" + Random.Range(1, 100)
- [ ] Cada cliente tiene receta aleatoria entre 1 y 99
- [ ] Historial refleja la receta pedida por cada cliente

## Historia 13: Satisfacción y Propina
**Título:** Como jugador, satisfacción y propina se registran por cliente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] satisfaccion es un valor 1-5 (nivel de satisfacción)
- [ ] propina es un monto entero en CLP
- [ ] Ambos se guardan en HistorialCliente por cada cliente
- [ ] Promedios pueden calcularse desde el historial

## Historia 14: Progreso Ponderado CH22
**Título:** Como jugador, el progreso CH22 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Fórmula: clientes atendidos (60%) + distribución por personalidad (25%) + historial (15%)
- [ ] currentPoints += Mathf.RoundToInt(60f * totalClientesAtendidos / clientesMeta) - max 60%
- [ ] currentPoints += Mathf.RoundToInt(25f * totalPersonajes / totalClientesAtendidos) - max 25%
- [ ] currentPoints += Mathf.RoundToInt(15f * historialClientes.Count / 100f) - max 15%
- [ ] Mathf.Clamp(currentPoints, 0, 100) asegura rango 0-100
- [ ] Consistente con patrón universal adaptado

## Historia 15: Progreso por Distribución de Personalidad
**Título:** Como jugador, distribución de personalidades afecta progreso  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] totalPersonajes = suma de todos los valores en clientesPorPersonalidad
- [ ] Si totalClientesAtendidos = 0, progreso distribución = 0 (evitar división por cero)
- [ ] Distribución equilibrada contribuye más al progreso

## Historia 16: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDestroy - cleanup (verificar eventos que desuscribir si aplica)
- [ ] totalClientesAtendidos, clientesPorPersonalidad, historialClientes limpieza
- [ ] Sin memory leaks de datos de clientes

## Historia 17: Integración con Economía
**Título:** Como jugador, sistema de clientes integra con EconomyManager  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Propinas de clientes contribuyen a economía total
- [ ] totalGastos o ingresos pueden verse afectados por satisfacción del cliente
- [ ] Sistema consistente con Chapter21_SistemaEconomía

## Historia 18: Meta de Clientes Ajustable
**Título:** Como jugador, la meta de clientes es configurable  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] clientesMeta es configurable en Inspector (default: 100)
- [ ] Puede ajustarse a 50, 150 o según necesidad del diseño
- [ ] CheckCH22Progress() usa el valor actual de clientesMeta

## Historia 19: Integración con Progresión
**Título:** Como jugador, sistema de clientes integra con sistema de nivelación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] totalClientesAtendidos contribuye al progreso general
- [ ] Niveles más altos pueden aumentar clientesMeta o desbloquear tipos especiales
- [ ] No hay conflicto entre clientes y progresión

## Historia 20: Validación Cruzada
**Título:** Como desarrollador, capítulo 22 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH22Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado (60/25/15 adaptado)
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter22_SistemaClientesAvanzado.cs