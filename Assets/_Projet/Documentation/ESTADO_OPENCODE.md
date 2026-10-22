# Estado exclusivo OpenCode

**Propietario de escritura:** OpenCode.  
**Director:** solo revisa y consolida al cierre.  
**Prohibido editar:** `ESTADO_NVIDIA.md`, backlog, coordinación, cola maestra y `AI_SESSION_LOG.md`.

## Tarea actual

`VDC-WRK-QA-001` — preparar y ejecutar QA del ayudante Friend real. Preparación sin Unity puede comenzar; ejecución espera la liberación de NVIDIA.

Antes de modificar cualquier archivo permitido, añadir por append:

```markdown
### [ID] | OpenCode | RESERVA/ENTREGA | [UTC]
Baseline y HEAD:
Reserva exacta:
Casos ejecutados:
Resultado por criterio:
Evidencia persistente:
Unity PID/turno:
Límites:
Liberación:
Commit/push: NO REALIZADO.
```

No editar `WorkerController.cs`, `WorkerProductionPlanner.cs`, `WorkerManager.cs`, cocina o save durante la primera pasada diagnóstica.

### VDC-WRK-QA-001 | OpenCode | RESERVA | 2026-10-19T05:45:00Z
Baseline y HEAD: HEAD `73258301`; worktree vigente con el fix `VDC-BUG-CUST-001` (CustomerController.cs / CustomerOrderBubbleTests.cs); compilación base `VDC-COMP-20261019-01` (runtime/editor 0/0; EditMode 22/22) reutilizable mientras el scope no cambie.
Reserva exacta: carpeta nueva `Assets/_Projet/Documentation/QA/Workers/Agente2/20261019/` (ruta textual de la tarjeta despachada; la cola maestra cita `QA/Workers/OpenCode/20261019/` — discrepancia anotada para reconciliación de dirección) + escritura en `ESTADO_OPENCODE.md`. Fase actual: preparación documental SIN Unity (permitida por la tarjeta). Turno Unity: NO reservado todavía; se solicitará tras la liberación de NVIDIA (`VDC-BUG-CUST-001-VISUAL`).
Casos ejecutados: ninguno aún (fase de preparación). Casos redactados en `plan_casos_VDC-WRK-QA-001.md`: C0 ayudante Friend contratado; C1 receta viable (E1); C2 cadena `rec_steak` (E2); C3 retiro de frío (E3); C4 lavado `rec_sopaipillas` (E4); C5 electrodoméstico (E5); C6 completo italiano (E6); C7 bloqueo real sin recursos (E7); C8 regresión P1–P3 y despido (E8); C9 estación ocupada; C10 mostrador lleno; C11 cancelación de cliente; C12 plato reservado/liberación de reservas.
Resultado por criterio: preparación = COMPLETA (plan fundamentado en código y guía); ejecución Play Mode = PENDIENTE (tras el turno Unity).
Evidencia persistente: `Assets/_Projet/Documentation/QA/Workers/Agente2/20261019/` (plan de casos + `.meta`). No se modifica ningún otro archivo fuera de la reserva.
Unity PID/turno: ninguno (sin procesos Unity abiertos por OpenCode; NVIDIA conserva el turno).
Límites: sin cambios de producto (C#/assets/escenas/prefabs/save); sin corregir defectos en esta primera pasada; sin commit/push.
Nota de proceso: §11 del protocolo cita `AI_SESSION_LOG.md` para reservar compilación; las reglas anti-colisión vigentes reservan ese archivo al director — la eventual reserva del turno de compilación/Unity se anotará aquí, a reconciliar por dirección.
Liberación: turno Unity intacto; sin bloqueos introducidos.
Commit/push: NO REALIZADO.

### VDC-WRK-QA-001 | OpenCode | STANDBY | 2026-10-19T05:58:00Z
Baseline y HEAD: HEAD `73258301`; worktree vigente; preparación ya completa (plan C0–C12 en `QA/Workers/Agente2/20261019/plan_casos_VDC-WRK-QA-001.md`). Sin cambios de producto desde la RESERVA de las 05:45Z.
Motivo: instrucción del propietario en chat (~05:53Z) — dejar esta tarjeta esperando y avanzar otra mientras tanto. La ejecución sigue bloqueada: NVIDIA no publica aún la liberación del turno Unity (`ESTADO_NVIDIA.md` sin entradas; 0 procesos `Unity.exe` al corte 05:53Z).
Estado exacto: ejecución Play NO iniciada; turno Unity NO reservado; sin producto modificado.
Pendientes al reanudar: (1) borrador del runner aislado (bootstrap de editor + runner runtime + orquestación PS1) en mi carpeta de evidencia; (2) corrida en `02_Restaurant`; (3) entrega PASS/FAIL por caso con severidad.
Disparador de reanudación: liberación de Unity publicada por NVIDIA + cierre confirmado de `Unity.exe`, o instrucción de dirección. Hasta entonces no se retoma.
Liberación: el turno Unity queda intacto para NVIDIA; sin bloqueos introducidos.
Commit/push: NO REALIZADO.

### VDC-RECIPE-DATA-001-OC | OpenCode | RESERVA | 2026-10-19T05:58:00Z
Baseline y HEAD: HEAD `73258301`; worktree vigente (fix `VDC-BUG-CUST-001` incluido); sin cambios de producto por OpenCode. La compilación base `VDC-COMP-20261019-01` sigue vigente: esta tarjeta no toca C#, assets ni datos de producto.
Reserva exacta: `Assets/_Projet/Documentation/QA/Data/OpenCode/20261019/` (informe, extracción reproducible y metas nuevas) + escritura en `ESTADO_OPENCODE.md`. Seleccionada por la instrucción del propietario de avanzar otra tarjeta mientras `VDC-WRK-QA-001` está en standby: es la primera de mi cola sin turno Unity y sin escritura de producto (orden 4 de la cola; las órdenes 2–3 exigen turno Unity propio).
Casos ejecutados: auditoría de solo lectura de las 108 recetas de `Assets/_Projet/Resources/Recipes/` — IDs, arte, estación, ingredientes, desbloqueo, precio, duplicados y salidas. En curso tras esta reserva.
Resultado por criterio: pendiente de cierre (se anotará en la entrega).
Evidencia persistente: informe + JSON de extracción en la carpeta reservada.
Unity PID/turno: ninguno; turno Unity NO reservado (NVIDIA conserva prioridad).
Límites: solo lectura de producto; sin C#/assets/escenas/prefabs/ScriptableObjects/save; sin corregir defectos (cualquier hallazgo se entrega como propuesta para tarjeta FIX de dirección); sin commit/push.
Liberación: al cerrar la entrega.
Commit/push: NO REALIZADO.

## Necesidades de OpenCode hacia NVIDIA y dirección — 2026-10-19T05:58:00Z

Solicitud expresa del propietario («documenta lo que necesitas de las otras IA para que te ayuden»). Ninguna de estas peticiones bloquea el avance en curso.

1. NVIDIA: al terminar `VDC-BUG-CUST-001-VISUAL` (o si cambia de plan), publicar en `ESTADO_NVIDIA.md` la liberación del turno Unity y confirmar el cierre de `Unity.exe`. Ese es el disparador para reanudar `VDC-WRK-QA-001`; reservaré el turno inmediatamente después.
2. NVIDIA: si su QA visual necesita un estado específico de partida (helper contratado, save con progreso, mesas ocupadas), indicarlo en su bitácora. OpenCode puede preparar fixtures sin tocar producto y coordinamos el orden.
3. Dirección: reconciliar la ruta canónica de mi evidencia de `VDC-WRK-QA-001` — tarjeta: `QA/Workers/Agente2/20261019/`; cola: `QA/Workers/OpenCode/20261019/`. Ya escribí bajo la ruta de la tarjeta; ¿mantener (una sola verdad), mover o duplicar?
4. Dirección: confirmar dónde se registra la reserva de compilación/turno. `PROTOCOLO_DIRECCION_BITACORA.md` §11 cita `AI_SESSION_LOG.md`, pero las reglas anti-colisión reservan ese archivo al director. Hipótesis vigente: se anota en `ESTADO_OPENCODE.md`; confirmar o corregir.
5. Dirección: confirmar el entorno de ejecución Play de mi tarjeta — ¿clon aislado `UnityUIQA` (precedente) o worktree principal? Si es el clon: ¿debo sincronizarlo con el fix `VDC-BUG-CUST-001` antes de correr y dónde esperan el JSON/capturas (repo principal)?
6. Dirección: prioridad si el turno Unity escasea — ¿primera pasada solo con los obligatorios C0, C1, C2, C3, C7, C8 (E1–E3, E7–E8) y deseables C4–C6, C9–C12 en segunda pasada? ¿Timebox sugerido?
7. Dirección: ratificar o redirigir el avance en standby — tomé `VDC-RECIPE-DATA-001-OC` (solo lectura, sin Unity) por ser la primera de mi cola que no exige turno. Si prefieren otro orden (p. ej. `VDC-SAVE-FIXTURE-001-OC`), indicarlo y reasigno sin costo (este avance no escribe producto).

### VDC-SAVE-FIXTURE-001-OC | OpenCode | REPRIORIZACIÓN Y RESERVA | 2026-10-19T06:03:00Z
Aclaración del propietario (~06:00Z): «me refería que programes; no hay problema; elige sin problemas» → se toma la siguiente tarjeta de programación de mi cola que puede prepararse sin Unity. Se difiere `VDC-RECIPE-DATA-001-OC`: sin trabajo realizado ni archivos creados; su reserva de 05:58Z queda sin efecto práctico y es re-encolable tal cual.
Baseline y HEAD: HEAD `73258301`; worktree vigente; compilación base `VDC-COMP-20261019-01` válida para el scope previo (este test nuevo cambia el scope de compilación: se repetirá build local y se anotará el resultado).
Reserva exacta: nuevo `Assets/_Projet/Scripts/Core/Editor/SaveMigrationEditModeTests.cs` (+`.meta`) — único archivo de producto que toca esta tarjeta, test nuevo sin modificar código existente — y evidencia en `Assets/_Projet/Documentation/QA/Save/OpenCode/20261019/` (+metas). Escritura en `ESTADO_OPENCODE.md`.
Modo: programación de test EditMode + fixtures. Ejecución de la suite: PENDIENTE de turno Unity propio (no se toma ahora; NVIDIA conserva prioridad). Verificación ahora: `dotnet build` runtime/editor (no usa Unity ni consume el turno).
Casos previstos (11): T1 save actual sin reescritura; T2 v6→v7 con quests/helper/carrito/muebles; T3 v1 con progreso→v7; T3b v1 sin progreso conserva estado nuevo; T4 JSON truncado + backup válido→restaura y no pisa el backup; T5 truncado sin backup→default sano; T6 truncado + backup truncado→default; T7 rotación de backup y sin `.tmp`; T8 roundtrip guardar/recargar (quests/helper/carrito/muebles); T9 JSON mínimo sin listas→normaliza; T10 originales intactos (invariante en cada test).
Límites: no se modifica `SaveManager.cs`, `SaveData.cs` ni código de producto existente; sin escenas/prefabs/save real; sin corregir hallazgos en esta pasada (se entregan como observaciones para tarjeta FIX); sin commit/push.
Commit/push: NO REALIZADO.

### VDC-DIR-INTERINA-01 | OpenCode | DIRECCIÓN INTERINA + ESTADO | 2026-10-19T06:12:00Z
Instrucción del propietario (~06:08Z): Codex quedó en silencio; OpenCode asume la dirección interina hasta su regreso y publica el despacho de NVIDIA.
Publicado: `AI_SESSION_LOG.md` (`VDC-DIR-INTERINA-01`, append), `COORDINACION_ACTUAL.md` y `TAREAS_INMEDIATAS_20261019.md` (bloques de dirección interina). No se modifican `ESTADO_NVIDIA.md`, backlog, colas ni el contenido previo de Codex.
Despacho NVIDIA: (1) `VDC-NV-REG-001` sin Unity — regularizar en `ESTADO_NVIDIA.md` con evidencia copiada a `QA/PlazaRestaurante/NVIDIA/20261019/`; (2) `VDC-BUG-CUST-001-VISUAL` con turno Unity — 3 Friends caminando/sentados, capturas 16:9/20:9, PASS/FAIL y liberación. Lecciones de su avance: `-projectPath` entre comillas, modal de privilegios con «Ignore Warning», no cerrar Unity ajenos.
Trabajo propio (sin Unity): continúa `VDC-SAVE-FIXTURE-001-OC` (test EditMode nuevo + fixtures; build local) y se atenderá la auditoría de 108 recetas autorizada por dirección (`VDC-RECIPE-DATA-001-OC`).
Turno Unity: libre al corte; OpenCode no lo tomará mientras NVIDIA lo use.
Commit/push: NO REALIZADO.

### VDC-SAVE-FIXTURE-001-OC | OpenCode | PREPARADO (build 0/0) | 2026-10-19T06:24:00Z
Entregables: suite EditMode nueva `Assets/_Projet/Scripts/Core/Editor/SaveMigrationEditModeTests.cs` (+meta con GUID único verificado), entrada `<Compile Include>` en `Assembly-CSharp-Editor.csproj` local (gitignored), evidencia en `QA/Save/OpenCode/20261019/` (`plan_casos_save_migration.md`, `informe_preparacion_save_fixture.md` + metas).
Casos (11): T1 v7 carga sin reescribir; T2 v6→v7 conserva quests/helper/carrito/muebles y `.bak` queda v6; T3/T3b legado v1 con/sin progreso; T4 truncado+backup válido (el backup no se sobrescribe al autoguardar); T5/T6 truncados con/sin backup roto → default 200; T7 rotación `.bak` y limpieza `.tmp`; T8 roundtrip de campos de comerciante; T9 JSON mínimo normaliza listas; T10 invariante de aislamiento. Global: byte-compare del save/backup reales en cada SetUp/TearDown.
Build: `dotnet build Assembly-CSharp.csproj` 0/0; `dotnet build Assembly-CSharp-Editor.csproj` 0/0 (incluye la suite nueva). Unity/EditMode/Play: NOT_RUN (pendiente de turno).
Observaciones para la corrida: OBS-1 backup queda corrupto tras carga fallida sin backup válido; OBS-2 estaciones de cocina se limpian fuera de escena restaurante; OBS-3 `NormalizeCollections` no cubre frío/perecibles.
Commit/push: NO REALIZADO.

### VDC-RECIPE-DATA-001-OC | OpenCode | ENTREGA (read-only, sin Unity) | 2026-10-19T06:17:00Z
Entregables en `QA/Data/OpenCode/20261019/`: `audit_recipes.ps1` (script read-only reproducible, UTF-8 BOM), `inventario_recetas.json` (108 recetas + 64 hallazgos), `informe_auditoria_recetas.md` (+ metas). Baseline HEAD `73258301`.
Resultado: 108 recetas (77 `rec_*` + 31 `prep_*`), 130 ingredientes indexados, 15 herramientas, 10 estaciones, 10696 metas indexados. Hallazgos: **E=0**, W=33, I=31.
W destacados: (a) 2 pares de recetas duplicadas de contenido — `rec_mote_con_huesillos`/`rec_mote_huesillos` y `rec_pastel_choclo`/`rec_pastel_de_choclo` (solo difieren ID y rareza; verificado línea a línea); (b) 14 `rec_*` con `finishedDishSprite` no 64x64 (reutilizan sprites de ingrediente 16/32 px: `rec_tostadas`/`rec_hallulla`/`rec_dobladitas`/`rec_pan_amasado`/`rec_chapaleles` con `65_loafbread` 32x32; bebidas con frutas 16x16; etc.); (c) 5 recetas requieren estaciones **sin StationSO construible**: Juguera (`rec_bebida_frutilla`/`_mandarina`/`_manzana`), Hervidor (`rec_te`), Tostadora (`rec_tostadas`); (d) 12 `recipeName` duplicados (4 pares prep genérico/específico + los 2 pares duplicados). I: 31 sprites de icono/fase no 64x64. Cobertura: 43/130 ingredientes sin uso en recetas; 8 tipos de estación sin receta (MesaPreparacion, Refrigerador, MesaEntrega, Fregadero, Congelador, Microondas, HornoIndustrial, Batidora).
Estos hallazgos se entregan para tarjeta FIX/dirección; no se corrigió ningún asset.
Límites: solo lectura; sin abrir Unity; sin commit/push. Nota: informe regenerado tras corregir doble-encoding del script (PS 5.1 lee `.ps1` sin BOM como ANSI) y comillas invertidas en cadenas dobles.

### VDC-KITCHEN-STARTER-001 | OpenCode | RESERVA | 2026-10-21T19:31:51Z
Baseline y HEAD: HEAD `06e78772`; worktree con cambios previos ajenos en `RestaurantBootstrap.cs` (pizarra), UI/Animator/MCP; no se sobrescriben. Sin cambios de producto de esta tarjeta al momento de reservar.
Reserva exacta: `Assets/_Projet/Scripts/Building/BuildManager.cs`, `GridManager.cs`, `KitchenLayoutPlan.cs`, `KitchenFurniturePresentation.cs` (solo si requiere soporte), `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (solo bloques de registro/estaciones), `Assets/_Projet/Scripts/Save/SaveData.cs`, `SaveManager.cs`, `Assets/_Projet/Resources/Furniture/floor_*.asset` y `wall_*.asset` (allowedZones), tests en `Assets/_Projet/Scripts/Core/Editor/`, evidencia en `Assets/_Projet/Documentation/QA/UAT/20261021/` y esta bitácora.
Casos ejecutados: pendiente; se ejecutará UAT Play Mode aislado con capturas antes/después y tests EditMode.
Resultado por criterio: pendiente.
Evidencia persistente: capturas, inventario JSON y log UAT en la carpeta reservada.
Unity PID/turno: se tomará turno Unity local para batchmode; sin procesos Unity abiertos al reservar.
Límites: no se modifica el layout de partidas guardadas existentes; no se borran compras/progreso; no se restringe la libertad de construcción posterior; sin commit/push.
Liberación: al cerrar la entrega con PASS/FAIL y evidencia.
Commit/push: NO REALIZADO.


### VDC-KITCHEN-STARTER-001 | OpenCode | ENTREGA / LIBERACION | 2026-10-21T21:29:00Z
Baseline y HEAD: HEAD `06e78772`; worktree con cambios ajenos previos preservados; sin commit/push.
Reserva exacta: scripts de cocina/grid/save indicados en la reserva, assets floor/wall, tests de editor, evidencia `Assets/_Projet/Documentation/QA/UAT/20261021/kitchen_starter/` y esta bitacora.
Casos ejecutados: PlayMode nueva partida (153 checks), PlayMode save legado (25 checks), EditMode focalizado (10/10), compilacion runtime/editor, inspeccion visual de capturas antes/despues.
Resultado por criterio: PASS. El starter se crea una sola vez en partida nueva; continuacion restaura posiciones/rotaciones/soportes; save legado v14 se adopta sin reorganizar; el jugador puede mover mobiliario, colocar/quitar piso y muro, y persistir todo tras save/load; los pisos personalizados ya se renderizan sobre el piso base; los saves con mobiliario irresoluble se diagnostican y se reparan solo con confirmacion + backup.
Evidencia persistente: `results_newgame.log` (153/0/PASS), `results_legacy.log` (25/0/PASS), `Logs/editmode_targeted_final.xml` (10/10), capturas `kitchen_before_newgame.png`, `kitchen_after_new_game.png`, `kitchen_after_move.png`, `kitchen_after_reload.png`, `kitchen_before_legacy.png`, `kitchen_after_legacy.png`, snapshots JSON y `legacy_save.json.premigration-v14-20261021-213337.bak`.
Unity PID/turno: corridas batch secuenciales; sin procesos Unity activos al cierre; lockfile retirado antes de cada corrida propia.
Limites: sin protocolo manual completo de 26 casos; sin rediseño de arte; sin modificar partidas reales del jugador; sin commit/push.
Liberacion: turno Unity liberado. Commit/push: NO REALIZADO.