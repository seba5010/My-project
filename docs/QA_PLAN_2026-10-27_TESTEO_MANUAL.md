# Villa del Chef — Plan de estabilización QA (27-10-2026)

Base: testeo manual de 18 páginas, log Unity adjunto y auditoría de main en commit bb08a0acac0396021afa482e974d2dbd60b8f2a1.

## P0 — Fallos verificables
- [x] PhoneMessageUI: preparar estructura antes de refrescar pestaña; NRE observado en RefreshMessageList:373 al ejecutar PhoneUIController.ShowMessages.
- [x] WorldClockManager: duración predeterminada día 20 minutos reales (5/6 s por minuto de juego). Mantener migración legacy existente; revisar otros consumidores de día de 900s.
- [ ] Arreglar verdaderamente el pipeline de mensajes, no sólo evitar NRE: mensajes generados, persistidos, visibles y clicables.
- [ ] Character pooling: ObjectPoolManager avisa que no existe prefab Customers. Registrar prefab/prewarm o deshabilitar intento hasta prefab real.
- [ ] Chapter09 inventario: IDs ing_carne_vacuno, ing_potato, ing_vienesa, ing_bread, ing_meat, etc. Verificar centralización de IDs y consumir sólo al confirmar.
- [ ] Chapter05_MemoriaServicios: CheckMaestria5Estrella incrementa por CADA plato, no cuando se llega a 5 estrellas; vincular a RecipeMasteryManager.GetStars y evento de upgrade, deduplicando recipeID. Auditar save previo antes de corregir contadores.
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