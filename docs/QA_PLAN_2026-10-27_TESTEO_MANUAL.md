# Villa del Chef — Plan de estabilización QA (27-10-2026)

Base: testeo manual de 18 páginas, log Unity adjunto y auditoría de main en commit bb08a0acac0396021afa482e974d2dbd60b8f2a1.

## P0 — Fallos verificables
- [x] PhoneMessageUI: preparar estructura antes de refrescar pestaña; NRE observado en RefreshMessageList:373 al ejecutar PhoneUIController.ShowMessages.
- [x] WorldClockManager: duración predeterminada día 20 minutos reales (5/6 s por minuto de juego). Mantener migración legacy existente; revisar otros consumidores de día de 900s.
- [x] Arreglar verdaderamente el pipeline de mensajes, no sólo evitar NRE: mensajes generados, persistidos, visibles y clicables.
- [x] Character pooling: ObjectPoolManager avisa que no existe prefab Customers. Registrar prefab/prewarm o deshabilitar intento hasta prefab real.
- [x] Chapter09 inventario: IDs ing_carne_vacuno, ing_potato, ing_vienesa, ing_bread, ing_meat, etc. Verificar centralización de IDs y consumir sólo al confirmar.
- [x] Chapter05_MemoriaServicios: CheckMaestria5Estrella incrementa por CADA plato, no cuando se llega a 5 estrellas; vincular a RecipeMasteryManager.GetStars y evento de upgrade, deduplicando recipeID. Auditar save previo antes de corregir contadores.
- [ ] Verificar error de cleanup al cerrar escena: SaveManager residual.

## P1 — Interfaz y UX obligatoria
- [ ] Regla global visual para todas las pantallas: no texto blanco ni demasiado claro sobre fondos de UI; usar texto oscuro legible, contraste auditado y estados enabled/disabled distinguibles.
- [ ] Reclamo de misiones: botón contrastado, sonido propio, modal recompensa+desbloqueos, efecto una sola vez y persistencia.
- [ ] HUD: trasladar Construir, Almacén, Inventario y Misiones a apps del teléfono; mantener comandas compactas desplegables y visibles sin oclusión.
- [ ] Radio: corregir scroll y botonera Play/Cola/Favoritos/Info; input consume teclas y deshabilita atajos del juego mientras hay foco; reactivar al salir; ocultar diagnóstico Openverse; conservar logs y estado real proveedor.
- [ ] Teléfono: pausa oculta o detrás del modal, no bloquea pulsaciones.
- [ ] Tienda: encabezado/información anclados, scroll independiente en catálogo; rediseñar contraste.
- [ ] NPC vendedor: corregir clipping y botones tapados por sprites; carta de restaurante con iconos de receta (no placeholders genéricos).
- [ ] Perfil/chat social/recetario/enciclopedia: mejorar jerarquía, tamaño, avatar, estados vacíos, pistas y transiciones. Respuestas sociales basadas en eventos, con límites y persistencia.
- [ ] Misión fijada: HUD contextual sólo cuando existe una fijada; mostrar historia, requisitos, progreso y botones.

## P2 — Sistemas y profundidad
- [ ] Reequilibrar espera comensal, tiempo receta, tiempo día y expiración: medir simulaciones, no subir espera arbitrariamente.
- [ ] Congelar/refrigerar comida terminada: estados Fresh/Chilled/Frozen/Thawing/Reheated/Expired; validación sanitaria y penalizaciones de calidad/tiempo. Integrar con PreservationManager y ambos actores, bloqueando explotación del inventario.
- [ ] WorkerController: pathfinding con puerta; ninguna transición por pared; recuperación de plato tras abandono cliente, reserva y cancelación de pedidos transaccionales.
- [ ] Experimentos/laboratorio: ítems seleccionables visibles, combinación compatible, nombres/cantidades y tutorial completo; estados éxito/fallo e incompatibles deshabilitados.
- [ ] Noche: variantes visuales de suelos y muros, NPC comerciantes se retiran, tienda 24/7 envío y recargo inmediato con tutorial.
- [ ] Frenesí: ícono entra/sale por eventos, locuciones 'Frenesí activado/desactivado', sonidos, sin duplicación.
- [ ] Audio diegético: horno, microondas, frío, etc. en AudioSource espacial con distancias, randomización y límites de voces.
- [ ] Conversaciones: diálogo ambiental entre grupos sentados, solo/pareja, cooldown y prioridad del pedido, respetando idiosincrasia NPC y sin bloquear servicio.

## Pruebas y criterio de aceptación
1. EditMode: sin errores de compilación, Quest rewards idempotentes, clock 20 min, Save migrations, RecipeMastery correcta, IDs ingredientes consistentes y estados preservación.
2. PlayMode: sin excepciones Unity; abrir/cerrar cada app 20 veces; escribir con teclas ligadas a gameplay sin cerrar teléfono; scroll en tres resoluciones/aspect ratios; navegación ayudante y congelado.
3. Capturas comparativas en teléfono 16:9, 19.5:9, 20:9 y PC, escala 100/125/150%; test visual de contrastes y áreas táctiles.
4. Audio y narrativa: eventos emitidos una sola vez; avisos con opción de silencio; snapshot test de texto de personajes.
5. Save: antigua v16, nueva, cierre/reapertura, cambio de escena, medianoche, sesión offline; no multiplicar recompensas ni platos.
6. Cada corrección debe adjuntar evidencia antes/después, test reproducible, nombre de commit, estado de la bitácora, sin afirmar PASS sin Unity batch/PlayMode real.

No se ha ejecutado Unity dentro de esta auditoría: commits en esta rama requieren validación de Unity Editor y aprobación antes de merge.

## Bitácora de correcciones Gravitas — 27-10-2026

### QA-P0-MSG-001 — Pipeline de mensajes del teléfono

- Estado final: **CORREGIDO**.
- Archivos: `PhoneMessageUI.cs`, `VillageMessageService.cs`, `VillageMessageServiceEditModeTests.cs`.
- Causa: `PhoneMessageUI` contenía dos métodos `EnsureInitialized()` con igual firma, lo que bloqueaba la compilación; además, `VillageMessageService` declaraba callbacks de guardado pero nunca se suscribía a `SaveManager`, aceptaba IDs repetidos y no persistía que un encargo ya había sido aceptado.
- Solución: inicialización única y previa al refresco, enlace explícito al ciclo load/save, deduplicación por `messageId`, aceptación de encargo idempotente y color oscuro para el feedback del teléfono.
- Prueba: Unity 6000.6.2f1, suite EditMode `VillageMessageServiceEditModeTests`.
- Resultado: **19/19 PASS**, 0 fallos, 0 omitidos; escaneo del log sin `NullReferenceException`, `MissingReferenceException` ni errores C#.
- Evidencia: `.gravitas/sessions/qa-integral-20261027/message-suite-final.xml` y `message-suite-final.log`.
- Commit relacionado: commit del módulo `fix(messages)` en esta rama.

### Norma visual QA-UI-COLOR-001 — Contraste textual

- Estado final: **PENDIENTE DE VALIDACIÓN VISUAL INTEGRAL**.
- Regla registrada: queda prohibido utilizar texto blanco o demasiado claro en teléfono, misiones, recompensas, comercio, Radio Elqui, recetario, inventario, laboratorio, chat, perfil y modales. La paleta debe usar texto oscuro cozy, contraste WCAG AA cuando corresponda, Safe Area y tamaños táctiles móviles adecuados.
- Primera aplicación: el feedback emergente de Mensajes dejó de usar `Color.white` y usa el tono oscuro canónico de la pantalla.
- Validación pendiente: capturas reales en 16:9, 19.5:9, 20:9 y PC durante la Fase 7.

### QA-P0-CLOCK-001 — Día de 20 minutos y migración legacy

- Estado final: **CORREGIDO**.
- Archivos: `WorldClockManager.cs`, `P0QuestClaimAndClockEditModeTests.cs`, `DayNightClockUI.cs`.
- Causa: el valor predeterminado ya había sido cambiado a 1200 segundos, pero faltaba una prueba ejecutable que impidiera volver accidentalmente al ciclo de 900 segundos y un comentario de UI aún documentaba 15 minutos.
- Solución: se conserva `900f` exclusivamente en `DeriveLegacyMinutes` para interpretar partidas antiguas; el tiempo nuevo se sincroniza con `RealSecondsPerFullDay = 1200f`. Se añadió una prueba de duración exacta y se corrigió la documentación de UI.
- Prueba: Unity 6000.6.2f1, `P0QuestClaimAndClockEditModeTests.RunP0TestsBatch`.
- Resultado: **6/6 PASS**, incluyendo medianoche, persistencia, campos legacy y duración exacta.
- Evidencia: `.gravitas/sessions/qa-integral-20261027/clock-p0-final.log`.
- Commit relacionado: commit del módulo `test(clock)` en esta rama.

### QA-P0-MASTERY-INV-001 — Maestría e inventario canónicos

- Estado final: **CORREGIDO**.
- Archivos: `RecipeMasteryManager.cs`, `InventoryManager.cs`, `Chapter09_InventoryIngredientes.cs`, `CrossAuditWave1EditModeTests.cs`.
- Causa: las filas duplicadas de maestría en saves antiguos dependían del orden de carga; además, IDs equivalentes (`ing_meat`/`ing_carne_vacuno`, `ing_bread`/`ing_pan`, `ing_potato`/`ing_papa`) podían mantener stocks paralelos. El capítulo 09 tampoco reconocía `bread` como ingrediente crítico.
- Solución: deduplicación conservadora por receta usando el mayor progreso real observado; estrellas siempre recalculadas desde servicios; claves normalizadas para transacciones sin reescribir IDs persistidos; conjunto crítico alineado con las claves canónicas.
- Compatibilidad: no cambia `SaveData`, no renombra assets ni claves guardadas y no suma filas duplicadas que pudieran otorgar progreso indebido.
- Prueba: Unity 6000.6.2f1, suite EditMode `CrossAuditWave1EditModeTests`.
- Resultado: **25/25 PASS**, 0 fallos, 0 omitidos; sin errores C#, `NullReferenceException`, `MissingReferenceException` ni assertions del motor.
- Evidencia: `.gravitas/sessions/qa-integral-20261027/mastery-inventory-final.xml` y `mastery-inventory-final.log`.
- Commit relacionado: commit del módulo `fix(progression)` en esta rama.

### QA-P0-POOL-001 — Pool de clientes idempotente

- Estado final: **CORREGIDO**.
- Archivos: `ObjectPoolManager.cs`, `CustomerManager.cs`, `CustomerController.cs`, `OrderLifecycleEditModeTests.cs`.
- Causa: el gestor intentaba consultar `Customers` aun sin plantilla registrada, el precalentamiento repetido inflaba la cola y un retorno duplicado podía entregar la misma instancia a dos solicitudes. `orderTaken` tampoco se reiniciaba explícitamente al reciclar un cliente.
- Solución: consulta previa `CanSpawn`, precalentamiento por capacidad faltante, registro de instancias ya en cola y reinicio simétrico de pedido, mesa, plato, estado y token de sesión.
- Prueba: Unity 6000.6.2f1, suite EditMode `OrderLifecycleEditModeTests`.
- Resultado: **11/11 PASS**, 0 fallos; sin `NullReferenceException`, `MissingReferenceException` ni advertencia de prefab `Customers`.
- Evidencia: `.gravitas/sessions/qa-integral-20261027/customer-pool-editmode-pass.xml` y `customer-pool-editmode-pass.log`.
- Commit relacionado: commit del módulo `fix(customers)` en esta rama.
