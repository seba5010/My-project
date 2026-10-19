# Análisis y distribución — pedidos narrativos, comandas y paciencia

**Corte:** 19 de octubre de 2026  
**Fuente recibida:** `Assets/_Drop/Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md`  
**Huella:** SHA-256 `3D709441C020C108F0F701B3F2CCFD1C1A595F2433AE62CC7561DE12088D3241`, 31.455 bytes  
**Resultado:** propuesta aceptada como insumo de planificación; no certifica implementación ni pruebas.

## 1. Diagnóstico contra el código real

| Área | Existe hoy | Brecha confirmada |
|---|---|---|
| Pedido autónomo | `CustomerController.SelectDishFromMenu`, `orderedDish`, registro en `Table` y evento `OnCustomerOrdered` | El fallback puede elegir una receta desbloqueada sin demostrar estación/cadena viable; falta contrato automatizado de “ordenable” |
| Paciencia | `currentPatience/maxPatience`, resta única con `Time.deltaTime`, penalización y salida | La burbuja no muestra `mm:ss`; no hay avisos de umbral ni prueba específica de penalización única/pool |
| Burbuja | Icono terminado, nombre de cliente/receta y anclaje corregidos por `VDC-BUG-CUST-001` | HU-003 está parcial; falta contador y validación visual pendiente antes de volver a tocar `CustomerController` |
| Pedido por comensal | `Table.pendingDinerOrders` conserva cliente, receta, servido y reserva | No hay `orderId` ni `customerSessionId`; la representación depende de referencias Unity y no sirve como historial durable |
| Grupos | Cada miembro registra pedido; `DisbandPartyAndLeave` retira al grupo completo | Falta prueba atómica de cancelación/reservas y proyección de una tarjeta con subfilas |
| Eventos | Existen `OnCustomerOrdered/Served/Left` y eventos de plato | Falta evento/consulta granular de estado; no debe crearse una segunda máquina de estados |
| Ayudante | Entrega primero, luego estación/listo/limpieza/cocina; planner evita producción ya atendida | `CollectWaitingRecipes` colapsa recetas iguales y no conserva urgencia por ticket; HU-013 requiere ranking por orden, no solo por receta |
| UI de comandas | No existe equivalente localizado | Faltan servicio de proyección, panel, tarjetas, contador, estados, urgencia y responsive 540×960/1600×900 |
| Narrativa | `CustomerSO` tiene líneas generales; diálogos mercantes usan datos authorados | No existe catálogo por evento/arquetipo/receta/franja ni presentador de pedido corto |
| Guardado | No se localizaron tickets activos persistentes | HU-014 queda bloqueada hasta política explícita; no usar `GetInstanceID` ni referencias a `MonoBehaviour` |

## 2. Solapamientos con trabajo vigente

- `HU-003` comparte `CustomerController` con `VDC-BUG-CUST-001`; primero debe cerrarse su revisión visual 16:9/20:9. El nuevo contador se implementa después, nunca dentro de la evidencia del bug anterior.
- `HU-013` depende de `VDC-WRK-QA-001`, actualmente reservada por OpenCode. La primera pasada sigue siendo diagnóstica; cualquier cambio del planner nace como tarjeta posterior.
- `HU-009` y `HU-018` alimentan `VDC-ATR-013` y `VDC-ATR-018`, pero esta épica solo construye el soporte de diálogo y comandas. Las historias profundas siguen en la cartera futura.
- `HU-005/006/015` requieren diseño visual. Como Antigravity falló, NVIDIA puede delegar las maquetas bajo protocolo §12, sin integrar escenas ni reemplazar arte.

## 3. Decisiones provisionales para no bloquear el reparto

Estas decisiones gobiernan prototipos y tests; el propietario puede cambiarlas antes de la integración final.

| ADR | Decisión provisional | Motivo |
|---|---|---|
| `ADR-ORDER-01` | Los tickets activos son runtime en el MVP. Al cargar una partida se inicia el restaurante cerrado, sin clientes/tickets en curso, sin premio ni penalización; no se implementa una restauración parcial falsa. | Es la única política segura hasta diseñar persistencia completa de clientes, mesas, platos, estaciones y tiempos. |
| `ADR-ORDER-02` | Si un integrante agota paciencia, se retira el grupo completo y se cancelan tickets restantes de forma atómica. | Conserva el comportamiento vigente y evita dos políticas simultáneas. |
| `ADR-ORDER-03` | Pedidos siempre automáticos; preparación automática solo con helper Friend contratado. No se agrega toggle automático/manual al MVP. | Reduce UI y mantiene la regla canónica del helper. |
| `ADR-ORDER-04` | No existe acción para extender paciencia en el MVP. | Mantiene legible el temporizador y evita un nuevo recurso/exploit. |
| `ADR-ORDER-05` | La pizarra es un modal compacto del HUD, separado del dock del teléfono, con cierre inmediato y sin pausar la simulación. | Sigue el documento fuente y evita invadir sistemas del teléfono. |

## 4. Épica distribuida — 16 tarjetas

### Dirección / decisiones

| ID | Estado | HU | Alcance | Aceptación |
|---|---|---|---|---|
| `VDC-ORD-001` | `POR_TOMAR` | 014 | Propietario revisa `ADR-ORDER-01..05`; dirección publica decisión final y contrato de IDs/guardado | Cinco decisiones `APROBADA` o reemplazadas; sin C# antes de cerrar ADR-01 |

### OpenCode — contratos, datos, tests y robustez

OpenCode mantiene primero `VDC-WRK-QA-001`. Ninguna tarjeta siguiente autoriza tocar sus archivos hasta entregar y liberar esa reserva.

| Orden | ID | Estado de cola | HU | Escritura permitida al activarse | Depende | Aceptación |
|---:|---|---|---|---|---|---|
| 1 | `VDC-ORD-002-OC` | `SIGUIENTE_TRAS_WRK_QA` | 001,004,011,012 | nuevo `OrderLifecycleEditModeTests.cs`, fixtures/evidencia; producto solo lectura | `VDC-WRK-QA-001` entregada | Tests rojos o baseline explícito para orden única, pausa, timeout, plato correcto/incorrecto, grupo y pool |
| 2 | `VDC-ORD-003-OC` | `ENCOLADA` | 005,007 | nuevos `OrderTicketView.cs`, `OrderBoardService.cs` y tests; no UI ni save | `VDC-ORD-002-OC` | Proyección reconstruible desde fuentes actuales, IDs de sesión únicos, sin autoridad paralela ni referencias persistidas |
| 3 | `VDC-ORD-007-OC` | `ENCOLADA` | 002,009,010,018 | nuevos `CustomerDialogueSO.cs`, `CustomerOrderDialoguePresenter.cs`, tests y datos aprobados; integración mínima reservada aparte | `VDC-ORD-006-DEL` | Receta exacta, prioridad historia→arquetipo→general, anti-repeat y avisos 60/30/10 una sola vez |
| 4 | `VDC-ORD-009-OC` | `ENCOLADA` | 005,006,007 | ampliar solo servicio/proyección/eventos y tests | `VDC-ORD-003-OC`, `VDC-ORD-004-NV` | Estados derivados reales, cancelación/servicio idempotentes, refresco sin suscripciones duplicadas |
| 5 | `VDC-ORD-012-OC` | `BLOQUEADA_DIAGNOSTICO` | 013 | `WorkerController.cs`, `WorkerProductionPlanner.cs` y tests focales solo tras nueva reserva | `VDC-WRK-QA-001`, `VDC-ORD-003-OC` | Ranking por ticket/urgencia/viabilidad, platos listos primero, sin doble cocina, starvation ni pedido zombie |
| 6 | `VDC-ORD-013-OC` | `BLOQUEADA_ADR` | 014 | fixtures legacy/save y, si se aprueba, schema exacto | `VDC-ORD-001`, `VDC-SAVE-001` | Política de carga demostrada; cero clientes/tickets/pagos duplicados y migración segura |
| 7 | `VDC-ORD-015-OC` | `P2_ENCOLADA` | 017 | nuevo resumen derivado y tests, sin datos personales | `VDC-ORD-009-OC` | Servidos/cancelados/tiempo medio coinciden con tickets concluidos y no mezclan activos |
| 8 | `VDC-ORD-016` | `BLOQUEADA_IMPLEMENTACION` | QA-01..18 | tests EditMode/PlayMode nuevos y evidencia OpenCode | `VDC-ORD-004..015` aplicables | Resultado individual PASS/FAIL/NOT_RUN, XML/log persistente y regresión completa |

### NVIDIA — gameplay, grupos, UI y Play Mode

NVIDIA mantiene primero `VDC-NV-REG-001`, luego `VDC-BUG-CUST-001-VISUAL`. Las tarjetas siguientes no pueden contaminar esa evidencia.

| Orden | ID | Estado de cola | HU | Escritura permitida al activarse | Depende | Aceptación |
|---:|---|---|---|---|---|---|
| 1 | `VDC-ORD-004-NV` | `SIGUIENTE_TRAS_BUG_VISUAL` | 001,011 | `CustomerController.cs`, `Table.cs`, `GameEvents.cs` bajo reserva exclusiva | `VDC-ORD-002-OC`, bug visual aceptado | Receta realmente ordenable, un evento/ticket, timeout y penalización una vez, plato incorrecto no cobra |
| 2 | `VDC-ORD-005-NV` | `ENCOLADA` | 003,004 | nuevo `CustomerPatienceCountdownUI.cs` e integración mínima en `CustomerController` | `VDC-ORD-004-NV` | `mm:ss` desde `currentPatience`, pausa real, sin negativos, oculta al servir y limpia al reusar pool |
| 3 | `VDC-ORD-011-NV` | `ENCOLADA` | 012 | `Table.cs`, `CustomerPartyController.cs`, integración de cliente bajo reserva | `VDC-ORD-004-NV`, `VDC-ORD-003-OC` | Cuatro subpedidos independientes; retirada grupal cancela y libera todo sin referencias huérfanas |
| 4 | `VDC-ORD-010-NV` | `ENCOLADA` | 005,006,008,015 | nuevo `OrderBoardUI.cs`, HUD/presentación y prefabs/escena expresamente reservados | `VDC-ORD-008-DEL`, `VDC-ORD-009-OC`, `VDC-ORD-011-NV` | Modal compacto, contador, estados/urgencia no solo color, mesa resaltable, 540×960 y 1600×900 |
| 5 | `VDC-ORD-014-NV` | `ENCOLADA` | 016 | tutorial/HUD únicamente dentro de rutas asignadas | `VDC-ORD-005-NV`, `VDC-ORD-010-NV` | Primera visita guiada, dos mesas manejables, diálogo no bloquea simulación y reglas reales intactas |
| 6 | `VDC-ORD-016` | `BLOQUEADA_IMPLEMENTACION` | QA Play/visual | evidencia `QA/Orders/NVIDIA/<fecha>/`; sin corregir durante diagnóstico | implementación P0/P1 | Tres flujos P0-A, cuatro pedidos P0-B, 10 servicios mixtos, capturas 16:9/20:9 y consola |

### Delegación controlada por NVIDIA — diseño sin tocar producto

Estas dos tarjetas pueden delegarse en paralelo cuando NVIDIA registre `DELEGACION` en `ESTADO_NVIDIA.md`. No toman Unity y escriben carpetas diferentes.

| ID | Estado | HU | Escritura permitida | Aceptación |
|---|---|---|---|---|
| `VDC-ORD-006-DEL` | `DELEGABLE_AHORA` | 002,009,010,018 | `Documentation/DesignProposals/VDC-ORD-006/` | Matriz authored es-CL por seis eventos y arquetipos, variables válidas, tres variantes relevantes, anti-repeat y revisión de ficción/patrimonio |
| `VDC-ORD-008-DEL` | `DELEGABLE_AHORA` | 003,005,006,008,015 | `Documentation/DesignProposals/VDC-ORD-008/` y mockups nuevos | Burbuja/pizarra desktop+portrait, estados normal/urgente/grupo, safe area, 44–48 px, sin reemplazar originales ni integrar escena |

## 5. Cobertura de las 18 historias

| Historias | Tarjetas |
|---|---|
| `HU-001` | `VDC-ORD-002-OC`, `VDC-ORD-004-NV` |
| `HU-002` | `VDC-ORD-006-DEL`, `VDC-ORD-007-OC` |
| `HU-003`–`004` | `VDC-ORD-005-NV`, `VDC-ORD-008-DEL` |
| `HU-005`–`008` | `VDC-ORD-003-OC`, `VDC-ORD-008-DEL`, `VDC-ORD-009-OC`, `VDC-ORD-010-NV` |
| `HU-009`–`010` | `VDC-ORD-006-DEL`, `VDC-ORD-007-OC` |
| `HU-011` | `VDC-ORD-002-OC`, `VDC-ORD-004-NV` |
| `HU-012` | `VDC-ORD-002-OC`, `VDC-ORD-011-NV` |
| `HU-013` | `VDC-ORD-012-OC` |
| `HU-014` | `VDC-ORD-001`, `VDC-ORD-013-OC` |
| `HU-015` | `VDC-ORD-008-DEL`, `VDC-ORD-010-NV` |
| `HU-016` | `VDC-ORD-014-NV` |
| `HU-017` | `VDC-ORD-015-OC` |
| `HU-018` | `VDC-ORD-006-DEL`, `VDC-ORD-007-OC` |

## 6. Secuencia inmediata sin colisiones

1. NVIDIA termina `VDC-NV-REG-001`; puede registrar en paralelo delegación documental de `VDC-ORD-006-DEL` y `VDC-ORD-008-DEL` a agentes distintos.
2. NVIDIA ejecuta y libera `VDC-BUG-CUST-001-VISUAL`; no añade todavía el contador.
3. OpenCode termina `VDC-WRK-QA-001` y entrega PASS/FAIL sin corregir.
4. OpenCode toma `VDC-ORD-002-OC` para fijar baseline/tests del lifecycle.
5. NVIDIA toma `VDC-ORD-004-NV`; OpenCode puede trabajar `VDC-ORD-003-OC` en archivos nuevos mientras no haya turno Unity activo.
6. Después se integran contador, grupos, modelo de estados y UI en ese orden. Save permanece bloqueado por ADR-01.

## 7. Prompts breves para despacho

**OpenCode — siguiente tras liberar helper:**

> Toma `VDC-ORD-002-OC`. Lee el Markdown fuente de `_Drop`, el análisis de distribución, AGENTS y protocolo de pruebas. Reserva solo un test nuevo y evidencia; producto queda en lectura. Cubre orden única, `currentPatience`, pausa, timeout/penalización única, plato correcto/incorrecto, dos pedidos iguales, grupo de cuatro y reutilización de pool. Publica baseline PASS/FAIL por caso; no corrijas C# de gameplay. Sin commit/push.

**NVIDIA — siguiente tras aceptar el bug visual:**

> Toma `VDC-ORD-004-NV` cuando `VDC-ORD-002-OC` esté entregada. Reserva `CustomerController.cs`, `Table.cs` y `GameEvents.cs`; implementa el mínimo para receta realmente ordenable, ticket/evento único y lifecycle idempotente. No construyas aún pizarra, diálogo, save ni contador. Ejecuta test focal y Play Mode de servicio/timeout; conserva FAIL y libera rutas. Sin commit/push.

**NVIDIA — delegación de diseño:**

> Registra `DELEGACION` para `VDC-ORD-006-DEL` y/o `VDC-ORD-008-DEL`, asignando agentes y carpetas distintas. Los delegados producen únicamente contenido authored o mockups nuevos dentro de `Documentation/DesignProposals`; no editan C#, escenas, prefabs, Resources ni assets originales, y no toman Unity. NVIDIA entrega comparativas; dirección y propietario aprueban.

No hay commit/push autorizado.
