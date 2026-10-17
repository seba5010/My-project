# VILLA DEL CHEF — SPRINT OPERATIVO DE ARRANQUE PARA EL AGENTE

**Objetivo inmediato:** que un nuevo agente deje de recorrer el repositorio indefinidamente y entregue la primera evidencia real de un turno jugable, sin reescribir el arte original. **No representa trabajo de código ejecutado.** Se dirige a `feature/gravitas-full-integration` SHA `de255cf0b5614dcf4e7b7a544733eb291064c966` al corte observado; verificar HEAD otra vez al comenzar.

## Regla de entrada (antes de escribir una línea)

1. Ejecutar `git status --short`, `git branch --show-current`, `git rev-parse HEAD`, `git remote -v`. Conservar registro. Si hay cambios sin commit, detener cualquier reparación invasiva y diagnosticar.
2. Leer `AGENTS.md`, `SPRITESHEET_INGESTION_GUIDE.md`, `ROADMAP.md`, `AI_SESSION_LOG.md` (últimas dos sesiones completas), `KNOWN_ISSUES.md`, `PROJECT_ALIGNMENT.md`, `MATRIZ_TRAZABILIDAD_GRAVITAS.md`, `00_LEEME_Y_DIAGNOSTICO.md`, decisiones DEC.
3. Abrir `02_Restaurant.unity` y revisar su serialización, `RestaurantBootstrap.cs`, `CookStationUI.cs`, `CookingStation.cs`, `RecipeManager.cs`, `InventoryManager.cs`, `CustomerController.cs`, `Table.cs`, `SaveManager.cs`. Registrar qué referencian realmente los prefabs.
4. Seleccionar una única tarea P0 sin bloquear otra escena. No implementar elementos no solicitados en la misma rama.
5. Entregar un manifiesto de pruebas y capturas planificadas **antes** de generar código. Si no se dispone de Editor Unity, clasificar `NOT_RUN` y proponer receta de ejecución local; no atribuir pruebas al repo.

## Sprint 0 — inspección reproducible sin mutación

**Conductor:** director. **Subagentes:** investigador repo (lectura), QA independiente (inspección).

- Inspeccionar `ProjectSettings/ProjectVersion.txt`, paquetes, escenas en build, prefabs y GUIDs sin cambiarlos.
- Localizar el botón exacto que abre `CookStationUI`, el prefab o la construcción dinámica, eventos que lo cierran, y cómo se accede a recetas desde una estación.
- Comparar panel actual en Game View con las capturas del propietario y la descripción del GDD; si las capturas no están en el repo, solicitar que se coloquen en carpeta de referencias, sin usar generación genérica sustitutiva.
- Recorrer la zona de cocina: estufa, parrilla, horno, mesón, mesa, acceso a comerciante, rutas del player y employee. Crear un mapa de colisiones y evidencias.
- Leer matriz de pruebas; elegir golden path de una receta accesible sin inventar datos de ingredientes ni merchant.

**Entrega:** `audit_baseline.md`: SHA; tabla `requisito → código → asset → prueba → estado`; lista priorizada de máximo 10 defectos; capturas Game View si es posible; no modificaciones fuera de documentación aprobada. **Gate:** si existe fallo C0/C1, resolverlo antes de embellecer interfaz.

## Sprint 1 — cocina física y selección de receta

**Conductor:** unity-programmer. **Diseño:** ui-art-director. **QA:** qa-independent.

**Escenario a reproducir:** nueva partida válida, jugador ante estación y toca/clic una sola vez. El panel debe mostrar título de estación, recetas compatibles, componentes requeridos/disponibles, imagen real existente, tiempo, porciones, progreso de maestría, botón cocinar solo si procede y cierre X que no cancela una preparación en curso.

**Checklist de construcción:**
- Un solo panel activo por estación, con listeners únicos; el popup aparece en safe area horizontal y se puede cerrar.
- No introducir `Canvas` superpuesto que bloquee clics del mundo al cerrar. Botones no recortados, scroll funcional.
- No consumir materiales cuando la receta está bloqueada, la estación está ocupada o hay doble tap.
- El inicio altera estado y visual (crudo/en cocción); el finish produce plato recogible y no factura automáticamente.
- La selección persiste tras cerrar y reabrir panel si la cocina sigue activa; botón `Recoger` es idempotente.
- Repetir con inventario insuficiente, receta incompatible, abrir/cerrar, abandonar escena y restaurar save.

**Archivos a localizar antes de editar:** `CookStationUI.cs`, `CookingStation.cs`, `RecipeManager.cs`, `RecipeSO.cs`, prefab UI, una estación en escena, `DeliveryCounter.cs`, data del ingrediente. Ajustar alcance formal Gravitas antes de tocar cualquier archivo. **Evidencias mínimas:** video de la secuencia, capturas antes/después, tests que protejan inventario y persistencia, diff y rollback.

**No hacer:** regenerar 50 alimentos, sustituir estaciones por primitivas, añadir minijuego temporal no pedido, reordenar la plaza, aumentar nivel artificialmente, introducir gemas/energía.

## Sprint 2 — primer servicio de mesa completo

**Escenario:** abrir restaurante, entra cliente solo, toma mesa, pide receta compatible, player cocina, helper recoge si existe, entrega al cliente correcto, cliente come, paga una vez, sale, mesa queda Dirty, worker limpia, mesa vuelve Available. Cerrar el local durante la espera no expulsa al cliente ni crea spawn nuevo. Guardar antes de pagar, recargar y verificar un solo cobro.

**Reglas de concurrencia:** 2 pedidos iguales para distintos clientes; 2 workers reservando; mostrador lleno; worker despedido durante trayecto; cliente ausente; cerrar estación. Cada cancelación libera token reservado sin perder pedido. QA debe forzar esos escenarios y contar transacciones.

**Salida:** matriz con estados antes/después y 5 casos PASS/FAIL; captura sin pedidos atascados; log por turno; video del recorrido, incluyendo cierre.

## Sprint 3 — comerciantes dentro de la cuadra

**Escenario:** pedido consume ingrediente existente, consultar stock de Bruno/Elena/Tomás según VendorSO y comprar a quien efectivamente lo venda. Antes de descontar monedas, validar precio, stock, capacidad de inventario y elegibilidad por nivel. Si falla cualquier validación no descontar ni entregar. Llevar ingrediente de regreso a la misma cocina. Los puestos se ubican a los costados del restaurante según propuesta espacial aprobada; no diseñar ciudad abierta ni crear una nueva calle arbitraria.

**Salida:** video proveedor→inventario→cocina; prueba compra exitosa e insuficiente, stock cero, restock, save/reload; ruta accesible tanto en teclado como touch.

## Sprint 4 — restaurante editable, aspecto isométrico y QA visual

**Escenario:** cerrar local, mover mesa, colocar estantería, rotar con sprites correspondientes, cambiar un suelo/paño sin romper GUID, comprobar que 2 NPCs y el player siguen pasando, abrir y servir. Orden por pivote de pies y correctas sombras de contacto.

**Salida:** comparativa de 3 capturas isométricas, QA de colisión con puertas y acceso, pruebas con 3 familias de sprite de escalas distintas. Rechazar arreglos masivos por PPU sin calibración.

## Sprint 5 — introducción narrativa y cierre de vertical slice

**Escenario:** nombre y personaje elegido → narración de voz inicial → tutorial inicial de cocina → primera compra → servicio completo → cierre sin expulsión → guardado → continuar. Un solo capítulo de los 12 propuestos (CH01), con tono chileno moderado y opción saltar. No codificar los otros 11 sin aprobar la biblia; primero demostrar que el engine de quest es reanudable.

**Salida:** gameplay de 5–10 minutos, 4 puntos de guardado y recarga, UI móvil, APK de prueba si Unity disponible. Definir para cada defecto: severidad, pasos reproducibles, evidencia y responsable.

## Matriz de decisión en cada cierre

| Condición observada | Acción del agente | Estado permitido |
|---|---|---|
| Compilación falla | aislar error y reparación mínima | FAIL; prohibido continuar a next sprint |
| Editor no disponible | entregar comandos de ejecución y marcar prueba | NOT_RUN, jamás PASS |
| Captura difiere del diseño querido | proponer wireframe y pedir aprobación, no reemplazar assets | VISUAL_PENDING |
| Sistema funcional, prueba Android pendiente | registrar evidencia PC/Editor y dependencia | PLAYMODE_PASS, no DEVICE_PASS |
| Historia no aprobada | guardar propuesta en biblia, no convertir a canon | PROPOSED |
| Prueba y visual aceptadas | actualizar matriz/bitácora, solicitar permiso de commit/push | CANDIDATE_FOR_DONE |

## Texto mínimo que el director debe devolver al usuario tras cada sprint

> Sprint / tarea / SHA: ...  
> Lo que se verificó realmente: ...  
> Lo que sigue fallando: ...  
> Evidencia compartible: ...  
> Archivos que cambiaron: ...  
> Requisito GDD/DEC que cumple: ...  
> Decisión visual/canon que necesita aprobación: ...  
> Commit/push: NO realizado; pendiente de aprobación expresa.  
> Próxima única tarea que queda desbloqueada: ...

## Criterio del primer gran avance

Solo declarar **VERTICAL SLICE G1 APROBADO** cuando un usuario pueda recorrer el juego en PC (y después Android) desde una partida nueva hasta un primer servicio pagado y cocina limpiada, con salvado/reanudación exitosa, UI de cocina aprobada visualmente y sin incidentes C0/C1 abiertos. Todo lo demás se mantiene en curso, aunque ya aparezca como `[x]` en ROADMAP histórico.
