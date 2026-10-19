# VILLA DEL CHEF — Historias de usuario: pedidos narrativos, comandas y paciencia

**Tipo:** especificación funcional y backlog ejecutable. **Fecha:** 19 de octubre de 2026.  
**Proyecto:** `seba5010/My-project`, Unity 6000.6.2f1.  
**Base de revisión:** `main@7325830111d509a66e5badfccd8fa135ececd8fe`.  
**Estado:** PROPUESTA — no se ha modificado código ni se han ejecutado pruebas nuevas.  
**Prioridad de producto:** cerrar primero la experiencia de un restaurante jugable en una cuadra de Vicuña. No se requiere ciudad completa, servicios en línea ni multijugador.

## 0. Objetivo y alcance

Que la atención del restaurante se sienta viva: el cliente entra, busca mesa, pide un plato disponible con una breve intervención narrativa, la comanda aparece en una pantalla visible, la espera se expresa en segundos reales de juego, el jugador o su ayudante pueden preparar y servir, y el cliente reacciona de forma coherente si recibe la comida a tiempo o abandona el local. Debe funcionar offline, en PC y móvil, sin IA generativa en tiempo real y sin barra de energía, gemas ni tickets.

**Regla de oro:** aprovechar las clases existentes antes de crear managers alternativos. El juego no debe depender de servicios externos para crear diálogos o pedidos.

### 0.1. Código real ya presente al revisar

| Sistema | Archivo | Evidencia observada | Brecha concreta |
|---|---|---|---|
| Vida del comensal | `Assets/_Projet/Scripts/Customers/CustomerController.cs` | `CustomerState.DecidingOrder`, `WaitingForFood`, `Eating`, `Paying`, `Leaving`; `orderedDish`; `currentPatience/maxPatience`; `OrderAndEatRoutine` resta `Time.deltaTime`; salida a 0 con pérdida de reputación | Texto de diálogo contextual, cuenta regresiva textual, mayor visibilidad de estado; proteger transiciones y UI |
| Burbujas | `CustomerController.EnsureOrderBubbleVisual()` | `orderBubble`, icono de receta, fondo visual, `patienceBar` y barra de relleno | Añadir `mm:ss` legible y avisos discretos sin destruir la estética actual |
| Perfil de cliente | `Assets/_Projet/Scripts/ScriptableObjects/CustomerSO.cs` | arquetipos, `basePatienceSeconds=60`, preferencias, `arrivalDialogue`, `satisfiedDialogue`, `angryDialogue` | Extender líneas por situación sin reemplazar los campos actuales |
| Pedidos individuales | `Assets/_Projet/Scripts/Restaurant/Table.cs` | `pendingDinerOrders` con `customer`, `recipe`, `isServed`, `isDeliveryReserved`, `deliveredDish`; `RegisterDinerOrder` y `RemoveDinerOrder` | ID de comanda único, proyección central, estado calculado, historial efímero |
| Pedidos grupales | `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` | miembros de grupo, mesa reservada, pedidos individuales | Mostrar comanda agrupada con una subfila por comensal; definir comportamiento ante abandonos |
| Eventos | `Assets/_Projet/Scripts/Core/GameEvents.cs` | `OnCustomerOrdered`, `OnCustomerServed`, `OnCustomerLeft`, `OnDishReady`, `OnDishDelivered` | Suscripción y publicación de cambios suficientes para refrescar la pizarra |
| Ayudante | `Assets/_Projet/Scripts/Workers/WorkerController.cs`; `WorkerProductionPlanner.cs` | detecta recetas pendientes, entrega y preparación autónomas | Seleccionar urgencias sin sobreproducción; no romper prioridad de entrega/recogida |
| HUD responsive | `Assets/_Projet/Scripts/UI/HUDController.cs`; `RestaurantHUDPresentation.cs` | HUD responsivo con safe area y dock de botones | Entrada de “Comandas”, contador y panel sin tapar teléfono ni cocina |
| Economía y cierre | `EconomyManager`, `RestaurantOperatingManager`, `RecipeMasteryManager` | consecuencias, propinas, cierre progresivo y maestría | Usar efectos existentes, sin pagos dobles ni salidas sin limpieza |

**Aclaración:** la existencia de código y resultados históricos de QA no certifica una prueba de esta nueva función. Todos los cambios siguientes requieren tests nuevos en Unity tras el último cambio.

## 1. Experiencia de jugador esperada

**Secuencia individual:**
1. Cliente entra por la puerta, busca una mesa válida y se sienta.
2. Tras una breve pausa de decisión, elige una receta realmente ordenable según nivel, estación y reglas del menú.
3. Se presenta una línea natural: «Buenas, ¿me preparas un completo italiano?». El plato se registra automáticamente: la lectura del diálogo **no bloquea** cocina, tiempo ni ruta.
4. Se enciende una burbuja con icono + paciencia y aparece la nueva comanda en «Comandas»; el contador es visible como `mm:ss`.
5. Jugador y ayudante ven el mismo pedido y pueden usar las estaciones físicas disponibles. El ayudante solo usa recursos existentes y reserva lo que necesita.
6. Si el plato llega y coincide con el pedido, se elimina de pendientes (o pasa a `Servido` solo en historial), el cliente come, paga y se va; la satisfacción afecta propina/reputación según reglas existentes.
7. Si llega a 0, el pedido se cancela, se liberan reservas, el cliente se retira con diálogo molesto y se aplica una sola penalización.

**Secuencia grupal:** una tarjeta «Mesa 03 — 3 clientes», con una línea por asiento y receta, tiempo independiente de cada comensal; un plato entregado solo resuelve la subfila correspondiente. La decisión actual de deshacer el grupo cuando un miembro agota la paciencia debe respetarse hasta aprobar un cambio de diseño; al retirarse, cancelar todos los pedidos restantes y liberar reservas de forma atómica.

## 2. Historias de usuario y criterios de aceptación

Las historias están ordenadas por dependencia, no por la cantidad de código.

### HU-001 — Pedir una receta de forma autónoma (P0)
**Como** cliente sentado **quiero** elegir una receta que el restaurante pueda ofrecer **para** recibir comida sin necesidad de que el jugador genere manualmente cada pedido.  
**Aceptación:** (a) hay exactamente un pedido activo por cliente; (b) `RecipeSO` no es null y es realmente ordenable; (c) no aparece una receta de una estación ausente, salvo plato válido ya preparado en mesón según regla existente; (d) al crear pedido se llama al registro actual de mesa y se emite `OnCustomerOrdered` una sola vez; (e) no se inventan insumos ni se hace auto-compra.

### HU-002 — Diálogo de pedido contextual (P0)
**Como** jugador **quiero** leer una frase corta del cliente que nombre exactamente su receta **para** conectar con la persona que estoy atendiendo.  
**Aceptación:** texto ligado al `orderedDish` vigente; plantillas por arquetipo y situación; ninguna frase dice «hamburguesa» si la receta es «completo»; idioma es-CL natural; máximo 1–2 líneas; no pausa la simulación salvo tutorial inicial aprobado.

### HU-003 — Identificar la receta sin leer diálogos (P0)
**Como** jugador **quiero** ver el icono del plato solicitado sobre el cliente **para** reaccionar rápidamente.  
**Aceptación:** mantener la burbuja ya existente y añadir el tiempo; icono real de la receta; fallback visual si falta icono; nunca usar imagen de hoja de sprites completa como icono.

### HU-004 — Cuenta regresiva visible en el personaje (P0)
**Como** jugador **quiero** ver un tiempo restante `mm:ss` **para** saber cuánto falta antes de que el cliente se vaya.  
**Aceptación:** lee `currentPatience` del CustomerController, NO crea un segundo temporizador; no muestra valores negativos, `00:00` conduce a abandono una vez; al entregar oculta el reloj; al pausar el juego se pausa junto con `Time.timeScale`; reinicio del pool limpia etiquetas y barras.

### HU-005 — Pantalla de comandas (P0)
**Como** jugador **quiero** abrir una lista global de pedidos **para** ver mesa, plato, estado y tiempo sin buscar clientes manualmente.  
**Aceptación:** botón «Comandas (N)», panel con tarjetas de pedidos aún válidos y contador, visual desktop/portrait, actualizaciones al entrar/servir/salir, cero registros huérfanos de clientes desactivados.

### HU-006 — Urgencias comprensibles (P0)
**Como** jugador **quiero** distinguir clientes tranquilos de impacientes **para** priorizar la producción.  
**Aceptación:** >60% verde «Tranquilo»; >30–60% amarillo «Esperando»; >10–30% naranja «Apurado»; 0–10% rojo «Por irse»; además del color usar icono/texto, sin parpadeo insistente; actualizaciones coherentes con el tiempo.

### HU-007 — Estado real del plato (P0)
**Como** jugador **quiero** saber si el pedido está recibido, bloqueado por ingrediente, preparándose, listo o en reparto **para** decidir qué tarea hacer.  
**Aceptación:** `Recibido`, `Faltan insumos/estación`, `En preparación`, `Listo en mostrador`, `En reparto`, `Servido`, `Cancelado/Abandonado`; estado derivado de fuentes existentes, sin forzar una segunda máquina de estados divergente; un plato en producción no crea otro pedido.

### HU-008 — Ver la mesa del pedido (P1)
**Como** jugador **quiero** seleccionar una comanda y destacar su mesa **para** ubicarla en el restaurante.  
**Aceptación:** toque en tarjeta centra/resalta mesa si la cámara lo permite; no teletransporta a NPCs ni interrumpe cocina/servicio; no roba foco mientras hay otro modal abierto.

### HU-009 — Personalidad de cliente (P1)
**Como** cliente impaciente, gourmet o turista **quiero** reaccionar de modo distinto **para** que mis visitas no parezcan repetidas.  
**Aceptación:** catálogo configurable en ScriptableObjects, al menos 3 variantes por evento relevante; filtros de repetición inmediata; preferencias reales y elección legal del menú; turistas hacen comentarios del entorno sin afirmar datos históricos inventados.

### HU-010 — Avisos por fases de espera (P1)
**Como** jugador **quiero** escuchar comentarios discretos cuando un cliente comienza a desesperarse **para** sentir la presión sin sufrir avisos constantes.  
**Aceptación:** texto/ícono opcional al cruzar 60%, 30% y 10%, con máximo una activación por umbral y pedido, audio corto opcional, ajustes accesibles; no se vuelve a mostrar la misma línea cada frame.

### HU-011 — Reacciones y consecuencias (P0)
**Como** jugador **quiero** que el resultado del servicio afecte la satisfacción **para** que atender bien tenga sentido.  
**Aceptación:** a tiempo pasa a comer/pagar; abandono aplica una sola sanción y no paga; entrega tardía no revive ticket cancelado; se reutilizan `OnCustomerServed`, economía y maestría, sin dobles monedas, XP o reputación.

### HU-012 — Grupos con pedidos individuales (P0)
**Como** grupo de dos a cuatro personas **queremos** pedir platos diferentes y ver nuestro servicio agrupado **para** ocupar una mesa de forma creíble.  
**Aceptación:** cada miembro tiene pedido y tiempo propios; el grupo tiene una tarjeta con 2–4 subfilas; si un miembro come no borra los otros; retirada grupal cancela tickets restantes según diseño vigente y libera sus reservas.

### HU-013 — Ayudante autónomo que prioriza sin trampas (P1)
**Como** jugador **quiero** que un ayudante contratado atienda primero órdenes viables y urgentes **para** reducir abandonos cuando estoy ocupado.  
**Aceptación:** usa `WorkerController` y `WorkerProductionPlanner`, no un segundo ayudante; priorización considera tiempo restante, tiempo estimado de cocina/ruta y disponibilidad real; platos listos se entregan antes de duplicar cocina; sin ayudante contratado el jugador controla manualmente; nunca crea ingredientes o atraviesa muros.

### HU-014 — Guardar y continuar sin duplicados (P0)
**Como** jugador **quiero** que al guardar y cargar los pedidos vigentes mantengan coherencia **para** no perder atención ni duplicar pagos.  
**Aceptación:** definir explícitamente si las comandas activas sobreviven la carga completa; si se implementa persistencia, serializar por IDs duraderos sin referencias Unity, restaurar restantes sin doble restar tiempo; migración para saves viejos; guardar/cargar no duplica clientes, platos, monedas ni tickets. No meter en save `GetInstanceID`/punteros a MonoBehaviours.

### HU-015 — Móvil legible y accesible (P0)
**Como** jugador en teléfono **quiero** abrir y cerrar la pizarra con una mano **para** atender pedidos sin obstruir controles.  
**Aceptación:** safe area, textos de por lo menos 14 px físicos cuando sea viable, controles táctiles de al menos 44–48 px, scroll, panel con cierre, resiste 540×960 y 1600×900, sin superposición con dock del teléfono ni modal de cocina; tiempos y textos no dependen solamente del color.

### HU-016 — Ritmo y tutorial (P1)
**Como** jugador nuevo **quiero** aprender pedidos y paciencia progresivamente **para** comprender el sistema sin presión excesiva.  
**Aceptación:** primera visita guiada, inicio con baja demanda, comanda y reloj destacados, primeras dos mesas manejables; los diálogos no bloquean la producción; el tutorial no altera reglas de guardado/reputación silenciosamente.

### HU-017 — Historial de jornada (P2)
**Como** dueño del restaurante **quiero** ver resumen de pedidos servidos, cancelados y tiempos medios **para** mejorar la atención.  
**Aceptación:** recuentos a partir de tickets realmente concluidos; sin guardar datos personales; resumen opcional al cierre; no se confunde con pedidos aún activos.

### HU-018 — Comentarios según el plato y ocasión (P2)
**Como** cliente recurrente **quiero** recordar mis preferencias o comentar una receta local **para** sentir continuidad narrativa.  
**Aceptación:** textos authored offline ligados a tags de receta, arquetipo, franja horaria o misión; evitar promesas de memoria individual si no se guarda esa relación; límites de variaciones y controles de repetición.

## 3. Diseño de interfaz recomendado

### 3.1. HUD
- Entrada compacta **«Comandas · 3»**, con señal urgente si alguna comanda tiene <=30% de paciencia. Ubicación definida mediante `RestaurantHUDPresentation`, sin ocupar el espacio reservado al teléfono.
- Burbuja sobre cliente: icono de receta, barra y `mm:ss`. En grupos, evitar solapar 4 burbujas: reducir o apilar con desplazamiento; la pizarra siempre ofrece detalle.
- Panel de comandas se puede cerrar sin alterar tiempo ni pedidos.

### 3.2. Ejemplo del panel

```
┌───────────────────────────────┐
│ COMANDAS PENDIENTES      ✕    │
│ 3 platos · 2 mesas            │
├───────────────────────────────┤
│ Mesa 01  ◉ URGENTE     00:12 │
│ 🍽️ Completo italiano          │
│ Estado: En preparación        │
│ [Ver mesa]                    │
├───────────────────────────────┤
│ Mesa 03 — 2 comensales        │
│ 🍲 Cazuela         00:49       │
│    Estado: Recibido           │
│ 🥘 Charquicán      00:35       │
│    Estado: Listo en mostrador │
├───────────────────────────────┤
│ Orden: menor paciencia primero│
└───────────────────────────────┘
```

**En móvil:** vista vertical, sin tarjetas gigantes ni fuentes reducidas; listar estados en dos líneas si es necesario. No permitir que la pizarra cubra simultáneamente controles principales, teléfono y mensajes de cocina.

## 4. Reglas de simulación y equilibrio

- **Tiempo base inicial:** mantener `CustomerSO.basePatienceSeconds` (actualmente por defecto 60 segundos); no cambiarlo globalmente sin juego de pruebas de balance. Distintos arquetipos pueden tener distintos valores configurables.
- **Inicio del reloj:** cuando se registra el pedido y el estado pasa a `WaitingForFood`, no al entrar en el mapa ni durante los dos segundos de decisión inicial.
- **Fuente de verdad:** `CustomerController.currentPatience`; tanto la burbuja como la comanda leen el mismo valor. El texto hace `CeilToInt(max(0,currentPatience))` y formatea `mm:ss` sin aumentar el tiempo real restante.
- **Pausa:** conservar `Time.deltaTime` escalado para que al pausar el juego no continúe el conteo. No utilizar `DateTime.Now` ni tiempo real/offline en la espera presencial sin una nueva decisión aprobada.
- **Umbrales:** respetar estados y mensajes aunque se salten porcentajes por frames lentos: detectar cruces en vez de comparar igualdad de floats.
- **Prioridad del ayudante:** entregar platos disponibles, terminar procesos en curso y resolver pedidos cuya urgencia lo justifique; proteger contra hambre/starvation y duplicación de elaboraciones. Un pedido imposible por falta de estación/recursos debe marcarse como bloqueado, no disparar loops infinitos.
- **Al salir:** cancelar atómicamente registro de mesa, reserva de camarero, visual y ticket. Los platos físicos ya preparados permanecen según política actual de mostrador/inventario, no se destruyen de forma arbitraria; no cobrar un pedido abandonado.
- **Cierre de local:** `RestaurantOperatingManager` no admite clientes nuevos; los presentes conservan su espera y pueden ser atendidos o irse con los efectos normales.
- **Clientes/grupos:** mantener por ahora la retirada grupal vigente cuando cualquier integrante agota paciencia; una política alternativa (abandono individual y grupo restante) requiere ADR.

### 4.1. Diálogo authored (sin IA en runtime)

Usar tablas `CustomerDialogueSO` o extensión no destructiva de `CustomerSO` con **evento** (`Arrival`, `Order`, `WaitingSoft`, `WaitingUrgent`, `Served`, `LeavingAngry`), **arquetipo**, etiquetas opcionales de **receta**, **franja horaria** y **historia**, además de `priority` y un anti-repeat por sesión. Plantillas reemplazan variables con datos reales: `{recipeName}`, `{playerName}` cuando es válido y `{tableLabel}`; escapar/sanitizar texto de datos. Priorizar diálogo de historia compatible, luego arquetipo, luego frase general. Nunca generar diálogos que inventen platos o recompensas.

**Ejemplos breves de tono chileno:**

| Tipo | Al pedir | Espera intermedia | Se va |
|---|---|---|---|
| Normal | «Buenas, ¿me preparas {recipeName}?» | «¿Le falta mucho a mi pedido?» | «Pucha, tengo que irme. Será para otra.» |
| Impaciente | «Una {recipeName}, por favor. Ando con poco tiempo.» | «Disculpa, ¿cómo va lo mío?» | «Ya esperé bastante. Hasta luego.» |
| Gourmet | «Hoy quisiera probar tu {recipeName}.» | «Ojalá no se pierda el punto del plato.» | «Qué pena, me quedé con las ganas.» |
| Turista | «Me recomendaron tu {recipeName}. ¿Lo puedo probar?» | «Huele rico, ¿estará pronto?» | «Tendré que pasar otro día.» |
| Grupo / familiar | «Nosotros vamos a pedir por separado, gracias.» | «¿Falta mucho para los otros platos?» | «Parece que tendremos que seguir camino.» |

Los textos son propuestas de autoría, no datos verificados de los personajes. Los personajes reales de la lista Friends se diferencian de los perfiles conductuales; preservar identidad y biografías que el propietario haya definido.

## 5. Arquitectura de integración sin reescritura general

### 5.1. Componentes propuestos

**Añadir (si no existen equivalentes):**
- `Scripts/Restaurant/OrderBoardService.cs`: índice derivado / representación de comandas **sin** segunda autoridad sobre pedidos. Se alimenta de `Table.pendingDinerOrders`, `CustomerManager.activeCustomers` y eventos para reconstruirse después de cargar o habilitar UI. No persistir referencias Unity.
- `Scripts/UI/OrderBoardUI.cs`: pizarra y filas; refresca vistas cuando cambian eventos y el texto `mm:ss` a frecuencia visual acotada (p. ej. 4–10 veces/segundo). El valor siempre se calcula desde `currentPatience`, no por una resta local.
- `Scripts/UI/CustomerPatienceCountdownUI.cs`: etiqueta junto a la burbuja actual, preservando iconos y fondos.
- `Scripts/ScriptableObjects/CustomerDialogueSO.cs` o campos opcionales de contenido para personalidades y situaciones.
- `Scripts/Customers/CustomerOrderDialoguePresenter.cs`: texto contextual encima del cliente o como globo corto, sin alterar la máquina de estados.
- `Scripts/Core/Editor/OrderBoardPatienceTests.cs`: validaciones EditMode y, cuando aplique, runner PlayMode aislado.

**Modificar mínimamente:** `CustomerController`, `Table`, `CustomerPartyController`, `HUDController`, `RestaurantHUDPresentation`, `GameEvents`, `WorkerController` y posiblemente el schema de guardado **solo** si se autoriza persistir pedidos activos. Revisar reservas de archivos antes de editarlos.

### 5.2. Modelo de visualización sugerido

```text
OrderTicketView (solo vista/proyección)
  orderId: ID único por solicitud real, no por prefab
  tableId: ID persistente del mueble si existe
  seatId: identificador de asiento o índice estable dentro de mesa
  customerSessionId: ID nuevo por aparición desde pool
  recipeId: RecipeSO.recipeID
  recipeName: dato autoritativo de RecipeSO
  icon: RecipeSO.icon
  remainingSeconds: CustomerController.currentPatience
  maximumSeconds: CustomerController.maxPatience
  status: derivado (pedido/producción/mesón/camino/servido/cancelado)
  isActive: cliente realmente esperando y pedido no servido
```

**No usar** `GetInstanceID` como identificador duradero, ni IDs que se reutilicen al devolver un cliente al pool. La identidad de una orden debe seguir siendo única entre apariciones.

### 5.3. Eventos propuestos

Ya existe `OnCustomerOrdered`, `OnCustomerServed`, `OnCustomerLeft`, `OnDishReady`, `OnDishDelivered`. El servicio de comandas puede usarlos, pero para distinguir una orden concreta de un evento de cliente genérico conviene evaluar eventos más específicos (`OnOrderStatusChanged(orderId,status)`, `OnOrderCancelled(orderId,reason)`) **sin reemplazar** los existentes. Desuscribir en `OnDisable/OnDestroy`. Asegurar idempotencia de cancelación/servicio/pago.

### 5.4. Rutas y prioridades

El planificador del ayudante recoge pedidos actualmente por recetas. Una extensión de priorización solo debe asignar trabajo si hay un cliente activo en `WaitingForFood`, un pedido no servido, estación y materiales reales o cadena de preparación factible, y reservas vigentes. Prohibir producción por urgencia si el cliente ya abandonó. Nunca cancelar una tarea física en mitad de commit sin rollback.

## 6. Casos de prueba obligatorios

| Caso | Situación | Criterio de aprobación |
|---|---|---|
| QA-01 | Un cliente pide un plato | Un registro, una burbuja, una comanda y un único evento |
| QA-02 | Paciencia 60→0 | Reloj correcto, sin negativos y exactamente un abandono/penalización |
| QA-03 | Pausa a 24 s | El tiempo queda fijo y continúa al reanudar |
| QA-04 | Plato correcto al segundo 1 | Detiene espera, retira ticket activo, inicia comer y paga una vez |
| QA-05 | Plato incorrecto | Se rechaza, conserva la comanda y no cobra |
| QA-06 | Dos clientes piden el mismo plato | Dos tickets distintos; servir uno no sirve al otro |
| QA-07 | Grupo de cuatro | Cuatro subpedidos, mesa completa y limpieza/abandono sin referencias huérfanas |
| QA-08 | Cliente sale y el pool reutiliza prefab | Ticket viejo desaparece y no contamina al nuevo |
| QA-09 | Cliente se va mientras ayudante cocina/reparte | No entrega a cliente inexistente; libera reservas, no duplica rewards |
| QA-10 | Estación/insumos inexistentes | Estado bloqueado honesto, sin pedidos imposibles ocultos ni bucle infinito |
| QA-11 | Menú de día y arquetipo Gourmet | Receta realmente elegible y texto coherente |
| QA-12 | Cierre del local con clientes esperando | No entran nuevos; los actuales concluyen o abandonan normalmente |
| QA-13 | Abrir y cerrar pizarra 20 veces | Cero duplicaciones de tarjetas/suscripciones; contador correcto |
| QA-14 | Retrato 540×960 y desktop 1600×900 | Iconos, `mm:ss`, botones y scroll legibles, sin pisar teléfono |
| QA-15 | Guardado, recarga y partida legacy | Se aplica política de persistencia aprobada, sin tickets zombies o double-charge |
| QA-16 | Avisos 60%,30%,10% | Cada umbral se notifica una vez, con icono/texto accesible |
| QA-17 | Mover/vender una mesa en construcción | Rechazos/limpieza consistentes, sin pedidos apuntando a mesa destruida |
| QA-18 | Restaurar escena con sim pausada y rota a portrait | No se pierde selección ni continúa cronómetro ficticio |

**Evidencia mínima:** log Unity, build SHA exacto, EditMode tests y PlayMode que demuestren pedido→cocinar→servir→cobrar y pedido→agotamiento→salir. Capturas de burbuja/pizarra desktop y portrait, además del recorrido de un grupo. Si falta Android físico, registrar `NOT RUN`, no inventar PASS.

## 7. Entrega por subagentes y dependencias

| Rol | Encargo | Archivos preferidos | Condición de entrega |
|---|---|---|---|
| Director/Integrador | Dejar cerrada política de persistencia, retirada grupal y UI, supervisar reservas y decisiones ADR | `ROADMAP.md`, `AI_SESSION_LOG.md`, nuevo plan | Backlog bloqueado por dependencias, criterios mensurables |
| Unity gameplay (NVIDIA) | HU-001,004,007,011,012 y base de proyección de orden | `CustomerController`, `Table`, servicio de orden, grupos | PlayMode 1+4 clientes, timeout correcto, no doble pago |
| UI/Arte (Antigravity) | HU-002,003,005,006,009,010,015: diseño y assets de burbuja/pizarra sin reemplazar originales | nuevos assets/maquetas y guías; C# solo si reservado | Capturas y review antes de integración; no construir UI gigante |
| Ayudante/IA de programación (OpenCode) | HU-013: ranking seguro de órdenes con `WorkerProductionPlanner` | `WorkerController`, `WorkerProductionPlanner` (solo con reserva) | No doble cocina ni órdenes zombies, E1–E8 regresión |
| Codex QA independiente | QA-01 a QA-18, escenarios adversarios y regresión | pruebas nuevas, copias Unity aisladas, evidencias | PASS/FAIL/NOT RUN por caso; devolver defectos a dueño |
| Narrativa/diseño | Plantillas autoradas por arquetipo, situación, receta y horario | `CustomerDialogueSO`/datos nuevos | Texto es-CL comprensible, variantes, sin incoherencias |

**Reglas de concurrencia:** solo un agente edita `CustomerController`, `Table`, `WorkerController`, `HUDController`, escena Unity o `SaveData` a la vez. El dueño de Unity ejecuta la escena principal; QA puede usar copias aisladas. Leer y respetar las reservas actuales de `COORDINACION_ACTUAL.md` y `AI_SESSION_LOG.md` antes de escribir. Preservar GUIDs, PNG originales, partidas y Word de investigación. No push sin aprobación del propietario.

## 8. Sprints de aceptación

### Sprint P0-A — Pedido comprensible
HU-001,002,003,004. Un cliente se sienta, pide receta coherente, aparece texto y burbuja `mm:ss`; demuestra salida real a 0 y servicio antes del fin. **Gate:** tres flujos en PlayMode sin excepciones.

### Sprint P0-B — Pizarra de comandas
HU-005,006,007,011,012,015. Tarjetas, urgencia, estados y grupos con tiempos individuales. **Gate:** 4 pedidos simultáneos en portrait y PC, pedido servido y cancelado desaparecen sin tickets zombis.

### Sprint P1-C — Autonomía y personalidad
HU-009,010,013,016. Variaciones por tipo y franja horaria, alertas una vez, ayudante priorizado. **Gate:** 10 servicios mixtos, pedidos duplicados y falta de recursos sin regresiones.

### Sprint P1-D — Persistencia e integración
HU-014, QA-01..18, balance. Definir si las comandas activas se guardan: esa decisión requiere prueba de escena, clientes y estaciones. **Gate:** prueba continuada de 30 min, cierre, guardado/carga, 0 fallas severas; mobile físico pendiente o probado explícitamente.

### Sprint P2-E — Encanto adicional
HU-008,017,018: seleccionar mesa, cierre de jornada con resultados y comentarios recordables. No bloquear P0 ni retrasar beta.

## 9. Decisiones que debe aprobar el propietario

- **ADR-ORDER-01:** ¿Los pedidos activos sobreviven completamente una recarga del juego, o se reinicia el turno al cargar? Recomendación: preservar partidas, pero no implementar carga de clientes en curso a medias; o se implementa el contrato completo, o se documenta una política segura de suspensión de jornada.
- **ADR-ORDER-02:** Cuando 1 de 4 se impacienta, ¿se va todo el grupo (comportamiento actual) o solo ese comensal? Recomendación inicial: respetar el comportamiento actual, revisarlo después del prototipo.
- **ADR-ORDER-03:** ¿La ayuda automática puede aceptar/apriorizar todas las comandas o debe existir una preferencia «automático / manual»? Recomendación: pedidos siempre registrados automáticamente; preparación automática solo con ayudante contratado, sin usar recursos inexistentes.
- **ADR-ORDER-04:** ¿Se admite una acción especial para pedir disculpas/extender paciencia? Recomendación: no incluir en MVP para evitar que el temporizador pierda sentido; evaluar luego como mejora de experiencia, con límite y costo claro.

## 10. Prompt de entrega para el coordinador IA (copiar)

> Actúa como coordinador del proyecto Unity Villa del Chef. Lee `AGENTS.md`, `Assets/_Projet/Documentation/COORDINACION_ACTUAL.md`, las últimas entradas de `Assets/_Projet/Documentation/AI_SESSION_LOG.md`, `ROADMAP.md`, los Word de diseño y este documento `Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md`. Implementa en etapas y **sin reescribir** la arquitectura actual las historias HU-001..HU-016. Prioriza pedidos narrativos, cuenta regresiva `mm:ss` ligada al `currentPatience` ya existente, pizarra de comandas con estados reales y atención autónoma por ayudante contratado. Cada persona/cliente conserva pedido individual; los grupos ocupan mesa y no comparten un reloj ficticio. La UI no debe mostrar una cuenta independiente. Usa diálogos es-CL autorados offline y exactamente el plato solicitado, con variantes de arquetipo y avisos limitados. Respeta los sistemas actuales `CustomerController`, `Table.pendingDinerOrders`, `GameEvents`, `WorkerController`, `RecipeManager`, `RestaurantHUDPresentation`, `SaveManager` y `RestaurantOperatingManager`. NO crees una segunda autoridad de pedidos o un segundo temporizador. Delega trabajo en responsables sin pisar archivos; registra reservas y evidencia. Primero implementa y prueba P0-A, después P0-B, P1-C y P1-D. Para cada historia: ID, cambios, prueba Ed/Play, screenshots, SHA, estado PASS/FAIL/NOT RUN y actualización append-only de bitácora. Ejecuta pruebas de clientes solos, grupos, timeout, reservas y objeto de pool. No anuncies 100% sin pruebas reales después del último cambio; no reemplaces arte existente, no cambies Word originales, no toques partidas del usuario, no hagas commit ni push sin autorización explícita.

## 11. Criterio de terminado de esta característica

1. Un cliente genera una solicitud reconocible con texto que nombra la receta exacta.
2. El jugador ve en tiempo real la comanda y segundos restantes, individual y por grupo.
3. La comanda se actualiza al cocinar, preparar, recoger, entregar y cancelar con estado verdadero.
4. Al agotarse la paciencia, la salida y penalización ocurren una sola vez, sin referencias colgadas.
5. El ayudante puede intervenir de manera autónoma pero físicamente realista; sin recursos inventados.
6. El HUD funciona en desktop y portrait, sin pisar controles existentes.
7. Los tests demuestran los casos críticos; la evidencia se vincula a un commit preciso y se anota en bitácora.

---

**Fin del documento.** Este archivo es una planificación nueva y no una modificación aplicada al repositorio.
