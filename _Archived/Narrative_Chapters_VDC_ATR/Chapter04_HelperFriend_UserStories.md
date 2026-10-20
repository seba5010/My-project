# Historias de Usuario - VDC-ATR-004: Capítulo 04 - Helper Friend

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 04 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` carga estado desde SaveManager.Instance?.CurrentSave
- [ ] Campos campaignContract, currentHelper, helperOrdersServed, helperServiceTime se cargan del save
- [ ] helperContracted se carga correctamente (false por defecto)
- [ ] ch04Unlocked se carga correctamente (false por defecto)
- [ ] helperHistory lista se inicializa vacía
- [ ] currentHelperSkills se inicializa en HelperSkills.None
- [ ] Se registran eventos apropiados para helper management
- [ ] Debug log: "[Chapter04_HelperFriend] Capítulo 4 inicializado"
- [ ] Verificación de progreso CheckCH04Progress() después de inicializar

## Historia 2: Contratar Ayudante
**Título:** Como jugador, puedo contratar un helper Friend  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Se puede establecer currentHelper = GameObject (referencia al prefab del helper)
- [ ] helperContracted se pone en true
- [ ] helperHistory.Add() agrega el nombre/ID del helper contratado
- [ ] Se verifica condición de desbloqueo CheckCH04Progress()
- [ ] currentHelperSkills se puede establecer en Inspector o código

## Historia 3: Ayudante Sirve Pedidos
**Título:** Como jugador, el helper sirve pedidos en la cocina  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] helperOrdersServed++ cuando el helper sirve un pedido
- [ ] helperServiceTime += Time.deltaTime o tiempo transcurrido
- [ ] Se actualiza el save con el nuevo total de órdenes servidas
- [ ] Progress CheckCH04Progress() se verifica después

## Historia 4: Desbloqueo del Capítulo 04
**Título:** Como jugador, sé cuándo el Capítulo 04 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] ch04Unlocked se pone en true cuando se cumplen condiciones
- [ ] save.ch04Unlocked = true se guarda correctamente
- [ ] ChapterUnlockedEvents.Trigger("CH04", ...) se dispara
- [ ] Condición de desbloqueo verificada en CheckCH04Progress()

## Historia 5: Historial de Ayudantes
**Título:** Como jugador, llevo la historia de ayudantes contratados  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] helperHistory lista se mantiene correctamente
- [ ] Cada helper contratado se agrega al historial (ej: "Helper_Tomas", "Helper_Maria")
- [ ] Capítulo 22 limita historial a 100, capítulo 04 no tiene límite especificado o diferente
- [ ] Puedo ver el historial en Inspector de Unity

## Historia 5: Habilidades del Helper
**Título:** Como jugador, las habilidades del helper se rastrean y usan  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] currentHelperSkills es del enum HelperSkills: None, Cooking, Serving, Cleaning, All
- [ ] None = sin habilidades asignadas
- [ ] Cooking = helper puede ayudar en cocción
- [ ] Serving = helper puede servir mesas
- [ ] Cleaning = helper puede limpiar
- [ ] All = todas las habilidades disponibles
- [ ] Se puede establecer en Inspector de Unity

## Historia 6: Helper Sin Contratar
**Título:** Como sistema, Initialize() maneja ausencia de helper contratado  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Si currentHelper es null al iniciar, no causa crash
- [ ] helperContracted permanece en false
- [ ] helperOrdersServed y helperServiceTime permanecen en 0
- [ ] Ejecución continúa normalmente, esperando contratación

## Historia 7: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada carga el estado del helper  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Al cargar save, currentHelper = save.currentHelper reference (o nombre string)
- [ ] helperContracted = save.helperContracted ?? false
- [ ] helperOrdersServed = save.helperOrdersServed ?? 0
- [ ] helperServiceTime = save.helperServiceTime ?? 0f
- [ ] helperHistory = save.helperHistory ?? new List<string>()
- [ ] currentHelperSkills = save.currentHelperSkills ?? HelperSkills.None

## Historia 7: Enum HelperSkills
**Título:** Como jugador, el enum de habilidades se usa correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] HelperSkills.None = valor 0, sin habilidades
- [ ] HelperSkills.Cooking = valor para cocción
- [ ] HelperSkills.Serving = valor para servicio
- [ ] HelperSkills.Cleaning = valor para limpieza
- [ ] HelperSkills.All = valor para todas habilidades
- [ ] Se puede serializar y guardar en save

## Historia 8: Referencia CampaignContract
**Título:** Como jugador, campaignContract se asigna correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] campaignContract field existe y es público
- [ ] Puede ser asignado en Inspector de Unity
- [ ] Opcional: FindObjectOfType<CampaignContract>() si no está asignado

## Historia 9: GameEvents Suscripción
**Título:** Como sistema, GameEvents se suscribe correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Suscripción a eventos relevantes en Initialize()
- [ ] No hay suscripciones duplicadas (verifica con `if` no ya suscrito)
- [ ] Eventos desuscriptos en OnDestroy()

## Historia 10: OnDestroy Limpieza
**Título:** Como sistema, OnDestroy limpia referencias correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] OnDesuscribe todos los eventos de GameEvents a los que se suscribió
- [ ] currentHelper = null limpieza
- [ ] helperHistory limpieza si es necesario
- [ ] Sin memory leaks de eventos

## Historia 11: Progreso Ponderado CH04
**Título:** Como jugador, el progreso CH04 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] GetProgress() retorna valor 0-100
- [ ] Cálculo basado en helperOrdersServed, helperServiceTime, helperContracted
- [ ] Fórmula ponderada consistente con patrón universal

## Historia 12: Helper con Habilidades Específicas
**Título:** Como jugador, un helper con habilidades específicas funciona mejor  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Helper con skills.Cooking ayuda más en recetas
- [ ] Helper con skills.Serving ayuda más en mesas
- [ ] Helper con skills.Cleaning ayuda más en limpieza
- [ ] Helper All ayuda en todas las áreas

## Historia 12: Tiempo de Servicio
**Título:** Como jugador, el tiempo de servicio se acumula correctamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] helperServiceTime += Time.deltaTime en cada frame o cuando sirve pedido
- [ ] Se reinicia o acumula según diseño
- [ ] Valor float preciso en logs y save

## Historia 13: Orders Servidos por Helper
**Título:** Como jugador, llevo la cuenta de órdenes que sirve el helper  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] helperOrdersServed++ cada vez que sirve un pedido
- [ ] Se guarda en save y se restaura al cargar
- [ ] Puede ser 0 si no hay helper o este aún no sirve pedidos

## Historia 14: Current Helper Referencia
**Título:** Como jugador, puedo referenciar el helper actual  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] currentHelper field es referencia a GameObject
- [ ] Puede ser null antes de contratar
- [ ] Después de contratar, referencia al GameObject del helper en escena
- [ ] Se puede acceder en Inspector

## Historia 15: Estado Helper Contractado
**Título:** Como jugador, sé el estado actual del helper  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] helperContractado boolean refleja si hay helper o no
- [ ] true = hay helper contratado y activo
- [ ] false = no hay helper o aún no contratado

## Historia 16: Límite de Historial (Comparación con Capítulo 22)
**Título:** Como desarrollador, sé la diferencia de límites de historial  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Capítulo 04: helperHistory sin límite especificado o límite suave
- [ ] Capítulo 22: historialClientes limitado a 100 entradas
- [ ] El diseño es intencional según funcionalidad

## Historia 17: Ayudante en Cocina
**Título:** Como jugador, el helper asiste en tareas de cocina  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Cuando currentHelperSkills incluye Cooking, helper puede ayudar
- [ ] Lógica de asistencia en CookingStation o similar
- [ ] No rompe si no hay skills.Cooking

## Historia 18: Ayudante en Limpieza
**Título:** Como jugador, el helper asiste en limpieza  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Cuando currentHelperSkills incluye Cleaning, helper puede limpiar
- [ ] Lógica de limpieza en áreas designadas
- [ ] No rompe si no hay skills.Cleaning

## Historia 19: Ayudante Sirviendo Mesas
**Título:** Como jugador, el helper ayuda en servicio de mesas  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- [ ] Cuando currentHelperSkills incluye Serving, helper puede servir
- [ ] Lógica de servicio en mesas y clientes
- [ ] No rompe si no hay skills.Serving

## Historia 20: Build y Compilación
**Título:** Como desarrollador, el capítulo 04 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] C# compilation sin errores en Chapter04_HelperFriend.cs
- [ ] No hay referencias faltantes a VillaDelChef.* namespaces
- [ ] Build pasa correctamente

---
*Historias generadas con verificación de lógica existente en Chapter04_HelperFriend.cs*