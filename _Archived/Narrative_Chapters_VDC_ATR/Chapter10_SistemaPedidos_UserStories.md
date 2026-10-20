# Historias de Usuario - VDC-ATR-010: Capítulo 10 - Sistema de Pedidos
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 10 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalPedidosProcesados = save.totalPedidosProcesados ?? 0`
- ✅ `pedidosEnColaActual = save.pedidosEnColaActual ?? 0`
- ✅ `tiempoMaximoEspera = save.tiempoMaximoEspera ?? 30f`
- ✅ `ch10Unlocked = save.ch10Unlocked ?? false`
- ✅ `historialPedidos = save.historialPedidos ?? new List<HistorialPedido>()`
- ✅ Suscripción a eventos: `GameEvents.OnOrderStarted`, `GameEvents.OnOrderCompleted`
- ✅ Debug log: `"[Chapter10_SistemaPedidos] Capítulo 10 inicializado"`

## Historia 2: Registro de Inicio de Pedido
**Título:** Como jugador, cada nuevo pedido iniciado se registra y encola  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnOrderStarted(CustomerSO customer, RecipeSO recipe)` se dispara al iniciar un pedido
- ✅ Manejo seguro contra null: si `customer == null || recipe == null` retorna inmediatamente
- ✅ `pedidosEnColaActual = Mathf.Min(pedidosEnColaActual + 1, tamanioMaximoCola)` respeta límite de cola
- ✅ Crea entrada `HistorialPedido` con `fechaHora`, `clienteID`, `recetaID`, `tiempoEspera = 0`, `completadoExitoso = false`
- ✅ `totalPedidosProcesados++` incrementa contador
- ✅ Llama a `CheckCH10Progress()`

## Historia 3: Completar Pedido y Calcular Propina
**Título:** Como jugador, completar un pedido actualiza la cola y calcula el tiempo de espera y propina  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnOrderCompleted(CustomerSO customer, RecipeSO recipe, bool success)` se dispara al entregar
- ✅ `pedidosEnColaActual = Mathf.Max(pedidosEnColaActual - 1, 0)` decrementa pedidos en cola con clamp
- ✅ Actualiza último pedido en historial: `tiempoEspera = CalcularTiempoEspera()` y `completadoExitoso = success`
- ✅ Si `success == true`, calcula propina: base 20 + bonificación por rapidez proporcional al tiempo restante
- ✅ Si `success == false`, `propinaRecibida = 0`
- ✅ Llama a `CheckCH10Progress()`

## Historia 4: Historial de Pedidos Acotado
**Título:** Como sistema, el historial de pedidos persiste y mantiene tamaño óptimo  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `RegistrarPedido(HistorialPedido pedido)` añade pedido a la lista
- ✅ Límite suave de 50 pedidos: cuando `historialPedidos.Count > 50`, ejecuta `RemoveAt(0)`
- ✅ Guarda en save: `totalPedidosProcesados`, `pedidosEnColaActual`, `tiempoMaximoEspera`, `ch10Unlocked`, `historialPedidos`
- ✅ Método `GetHistorialPedidos()` retorna la lista actual

## Historia 5: Cálculo de Tiempo Promedio de Espera
**Título:** Como jugador y sistema, puedo consultar el tiempo promedio de atención  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `GetTiempoPromedioEspera()` retorna 0f si no hay pedidos
- ✅ Itera sobre `historialPedidos`, sumando `pedido.tiempoEspera` y dividiendo por `Count`
- ✅ Provee métrica para balance y evaluación de velocidad de cocina

## Historia 6: Desbloqueo del Capítulo 10
**Título:** Como jugador, sé cuándo el Capítulo 10 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH10Progress()` evalúa condición: `totalPedidosProcesados >= 30 && !ch10Unlocked`
- ✅ Al cumplirse: `ch10Unlocked = true`
- ✅ Actualiza `SaveManager.Instance?.CurrentSave` con `ch10Unlocked = true` y datos de pedidos
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH10", "Sistema de Pedidos")`
- ✅ Debug log: `"[Chapter10_SistemaPedidos] CH10 desbloqueado: 30 pedidos procesados"`

## Historia 7: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el progreso global del capítulo se calcula fielmente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entero clampeado entre 0 y 100
- ✅ Pedidos procesados (50% ponderado): `50f * totalPedidosProcesados / 30f` (máx 50% a 30 pedidos)
- ✅ Pedidos en cola (30% ponderado): menor cola da más puntos `30f * (1f - pedidosEnColaActual / tamanioMaximoCola)`
- ✅ Tiempo de espera (20% ponderado): menor espera da más puntos `20f * (1f - tiempoPromedio / tiempoMaximoEspera)`

## Historia 8: Limpieza de Eventos en OnDestroy
**Título:** Como sistema, los eventos se desuscriben al destruir el componente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `GameEvents.OnOrderStarted -= OnOrderStarted`
- ✅ `OnDestroy()` desuscribe `GameEvents.OnOrderCompleted -= OnOrderCompleted`
- ✅ Previene memory leaks y llamadas sobre instancias destruidas

## Historia 9: Eventos Estáticos Propios
**Título:** Como desarrollador, el capítulo provee su propia clase de eventos estáticos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ Clase estática `Chapter10Events` declarada en el archivo
- ✅ Evento estático `Action OnCH10Unlocked`
- ✅ Método `TriggerCH10Unlocked()` invoca `OnCH10Unlocked?.Invoke()`

## Historia 10: Build y Compatibilidad de Ensamblado
**Título:** Como desarrollador, el capítulo 10 compila y satisface la arquitectura  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación limpia sin dependencias circulares
- ✅ `CampaignContract campaignContract` asignable desde Inspector
- ✅ Compatible con `CustomerSO`, `RecipeSO`, `GameEvents` y `SaveData`

---
*Verificado contra código fuente real de `Chapter10_SistemaPedidos.cs`*