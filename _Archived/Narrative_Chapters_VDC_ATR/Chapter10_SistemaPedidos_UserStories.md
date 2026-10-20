# Historias de Usuario - VDC-ATR-010: Capítulo 10 - Sistema Pedidos

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 10 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, pedidosTotales, pedidosPendientes, pedidosCompletados se cargan del save
- [ ] ch10Unlocked se carga correctamente (false por defecto)
- [ ] Lista de pedidos activos vacía o cargada del save
- [ ] Debug log: "[Chapter10_SistemaPedidos] Capítulo 10 inicializado"
- [ ] Verificación de progreso CheckCH10Progress() después de inicializar

## Historia 2: Crear Nuevo Pedido
**Título:** Como jugador, puedo crear un nuevo pedido  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Se agrega nuevo pedido a lista de pedidos activos
- [ ] pedidoID se genera automáticamente (ej: "pedido_001", "pedido_002")
- [ ] clienteAsociado se asigna correctamente
- [ ] listaDeRecetas se llena con recetas aleatorias o por cliente
- [ ] Se verifica condición de desbloqueo CheckCH10Progress()

## Historia 3: Completar Pedido
**Título:** Como jugador, puedo completar un pedido  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] pedido seleccionado se mueve de "pendientes" a "completados"
- [ ] pedidosCompletados++
- [ ] pedidosPendientes-- (si estaba en esa categoría)
- [ ] Se otorgan recompensas (oro, experiencia, reputación)
- [ ] Se verifica condición de desbloqueo CheckCH10Progress()

## Historia 4: Cancelar Pedido
**Título:** Como jugador, puedo cancelar un pedido  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] pedido seleccionado se remueve de lista activa
- [ ] No se otorgan recompensas por cancelado
- [ ] posible pérdida de reputación si cliente estaba satisfecho
- [ ] Se actualizan contadores apropiadamente

## Historia 5: Ver Estado de Pedido
**Título:** Como jugador, puedo ver estado de un pedido  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Obtener detalles: pedidoID, cliente, recetas, tiempo de creación
- [ ] Estado actual: "pendiente", "en_preparación", "completado", "cancelado"
- [ ] Tiempo de espera calculado: Time.time - tiempoCreación

## Historia 5: Prioridad de Pedidos
**Título:** Como jugador, pedidos tienen sistema de prioridad  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Algunos pedidos son "alta prioridad" (clientes VIP, tiempo límite)
- [ ] Pedidos alta prioridad aparecen primero en lista
- [ ] Si no se completan a tiempo, se marcan como cancelados

## Historia 6: Desbloqueo del Capítulo 10
**Título:** Como jugador, sé cuándo el Capítulo 10 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch10Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch10Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH10", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH10Progress()

## Historia 7: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado de pedidos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, pedidosTotales = save.pedidosTotales ?? 0
- [ ] pedidosPendientes = save.pedidosPendientes ?? 0
- [ ] pedidosCompletados = save.pedidosCompletados ?? 0
- [ ] ch10Unlocked = save.ch10Unlocked ?? false
- [ ] Lista de pedidos activos se restaura correctamente

## Historia 7: IDs de Pedido
**Título:** Como jugador, IDs de pedido son únicos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cada pedido tiene ID único (no se repiten)
- [ ] Formato consistente: "pedido_" + número o GUID
- [ ] IDs no se pierden al guardar y cargar

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: Eventos Estáticos
**Título:** Como sistema, GameEvents se suscribe a eventos de pedidos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos de pedidos en Initialize()
- [ ] No hay suscripciones duplicadas (verifica `if` antes de suscribir)
- [ ] OnDestroy desuscribe eventos

## Historia 9: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] Lista de pedidos limpieza si es necesario
- [ ] Sin memory leaks de eventos

## Historia 10: Progreso Ponderado CH10
**Título:** Como jugador, el progreso CH10 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en pedidosTotales, pedidosCompletados, pedidosPendientes
- [ ] Fórmula ponderada consistente con patrón universal (50% total + 30% completados + 20% pendientes%)

## Historia 11: Clientes VIP
**Título:** Como jugador, hay clientes VIP con pedidos especiales  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Algunos clientes son marcados como VIP
- [ ] Sus pedidos tienen prioridad alta
- [ ] Completar pedidos VIP da bonificación extra de reputación/oro

## Historia 11: Tiempo Límite de Pedidos
**Título:** Como jugador, pedidos tienen tiempo límite  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cada pedido tiene tiempo máximo para completarse
- [ ] Si tiempo expira, pedido se cancela automáticamente
- [ ] Display de tiempo restante en UI

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 10 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter10_SistemaPedidos.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

## Historia 11: Integración con Inventario
**Título:** Como jugador, pedidos integran con sistema de inventario  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al crear pedido, se verifican ingredientes en inventario
- [ ] Cocinar recetas decrementa ingredientesInventario automáticamente
- [ ] No se pueden completar pedidos si faltan ingredientes

## Historia 11: Clientes Frecuentes
**Título:** Como jugador, registro de clientes frecuentes  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Clientes que hacen pedidos repetidos son registrados
- [ ] Frecuencia de pedidos por cliente se lleva la cuenta
- [ ] Desbloqueos especiales por lealtad de cliente

## Historia 12: Validación de Recetas
**Título:** Como sistema, validación de recetas en pedidos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Cada pedido tiene recetas válidas del sistema
- [ ] Recetas inválidas o inexistentes se manejan gracefully
- [ ] No hay referencias a recetas que no existen

## Historia 12: Notificaciones de Pedido
**Título:** Como jugador, veo notificaciones de estado de pedido  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Al crear pedido: "Nuevo pedido recibido de {cliente}"
- [ ] Al completar pedido: "Pedido completado: {nombreReceta}"
- [ ] Al cancelar pedido: "Pedido cancelado: {nombreReceta}"

## Historia 13: Validación Cruzada
**Título:** Como desarrollador, capítulo 10 coherente con patrón universal  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene CampaignContract field
- [ ] Tiene Initialize() patrón
- [ ] Tiene CheckCH10Progress() verificación
- [ ] Tiene GetProgress() cálculo ponderado
- [ ] Tiene ChapterUnlockedEvents.Trigger() en desbloqueo
- [ ] Tiene OnDestroy() cleanup
- [ ] Ubicación: Assets/_Projet/Scripts/Narrative/Chapter10_SistemaPedidos.cs