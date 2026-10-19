# Colas de desarrollo NVIDIA y OpenCode

**Corte:** 19 de octubre de 2026  
**Total operativo:** 24 tarjetas, 12 por agente  
**Ejecución:** una sola tarjeta activa por agente; las demás permanecen `ENCOLADA`.

**Cartera futura:** existen 30 propuestas adicionales `VDC-ATR-001`–`VDC-ATR-030` en `CARTERA_HISTORIA_MECANICAS_20261019.md`. No forman parte de estas 24 posiciones ni autorizan trabajo hasta activación expresa de dirección.

**Épica P0 añadida:** `VDC-ORD-001`–`VDC-ORD-016` en `ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md`. No interrumpe las dos tarjetas ya activas, pero se inserta antes de cocina/servicio general cuando estas terminen.

**Expansión 2026 distribuida:** las 24 historias `VC-E01..24` se asignaron en `DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md`, reutilizando `VDC-ORD/VDC-ATR` y creando solo `VDC-EXP-001..007`. Comienza después de la cadena P0 de comandas; `VDC-EXP-006-DEL` y `007-DEL` pueden subdelegarse ya porque solo escriben propuestas separadas.

## Reglas anti-colisión

1. NVIDIA escribe únicamente `ESTADO_NVIDIA.md`, su carpeta de evidencia y los archivos que una tarjeta de corrección enumere expresamente.
2. OpenCode escribe únicamente `ESTADO_OPENCODE.md`, su carpeta de evidencia y los tests/datos enumerados por su tarjeta.
3. Solo el director modifica este documento, backlog, coordinación y `AI_SESSION_LOG.md`.
4. NVIDIA controla escenas, Game View, Play Mode, visual y dispositivo. OpenCode controla tests EditMode, fixtures, datos, auditorías y documentación técnica.
5. Cualquier C# o dato modificado invalida la evidencia anterior de su alcance. No se corrige un FAIL durante una tarjeta de diagnóstico: se entrega y dirección crea una tarjeta FIX exacta.
6. Un solo turno Unity. Mientras exista `Unity.exe` para este clon, nadie modifica C#, `.asmdef`, paquetes, escenas, prefabs, ScriptableObjects ni `.meta`.
7. Si Antigravity falla en una tarjeta de diseño, NVIDIA puede subdelegarla según `PROTOCOLO_DIRECCION_BITACORA.md` §12: registrar receptor/brief/rutas, crear solo variantes nuevas y entregar a revisión; dirección y propietario conservan la aceptación final.
8. Los comandos, esperas, lectura de XML y plantilla de evidencia ejecutables están en `GUIA_PRUEBAS_AGENTES_20261019.md`; los agentes deben reutilizar evidencia vigente antes de solicitar otra compilación.

## Cola NVIDIA — Unity, gameplay y visual

| Orden | ID | Estado | Escritura permitida | Unity | Aceptación |
|---:|---|---|---|---|---|
| 1 | `VDC-NV-REG-001` | `LISTA_AHORA_AVANCE_PREVIO` | `ESTADO_NVIDIA.md`, evidencia NVIDIA | No inicialmente | Reutilizar `VIC26-NVIDIA-OPERACION-01`: IDs, archivos, baseline, pasos y evidencia de lo ya terminado; sin rehacer producto. |
| 2 | `VDC-BUG-CUST-001-VISUAL` | `ENCOLADA` | evidencia `QA/Clientes/NVIDIA/20261019/` | Sí, primero | 3 Friends, caminar/sentarse, 16:9/20:9, plato/nombres/paciencia, consola. |
| 3 | `VDC-COOK-001-NV` | `ENCOLADA` | evidencia `QA/Cooking/NVIDIA/20261019/` | Sí | Primera apertura, giro, scroll, Chef/Ayudante, 10 ciclos RAW→plato, sin doble consumo. |
| 4 | `VDC-SERVICE-001-NV` | `ENCOLADA` | evidencia `QA/Service/NVIDIA/20261019/` | Sí | 10 servicios manuales: pedido, entrega, pago único, suciedad, limpieza y salida. |
| 5 | `VDC-PARTY-001-NV` | `ENCOLADA` | evidencia `QA/Parties/NVIDIA/20261019/` | Sí | Grupos 1–4, capacidades 1x1/2x2/larga, sillas vinculadas, abandono limpio. |
| 6 | `VDC-BUILD-001-NV` | `ENCOLADA` | evidencia `QA/Building/NVIDIA/20261019/` | Sí | Colocar/mover/rotar/vender/cancelar, sprites cardinales, rutas y recarga. |
| 7 | `VDC-AMBIENT-001-NV` | `ENCOLADA` | evidencia `QA/Characters/NVIDIA/20261019/` | Sí | Harness 59/59 o fallos exactos; Belial/Friends, pies, pivote, orientación y despawn. |
| 8 | `VDC-UI-001-NV` | `ENCOLADA` | evidencia `QA/UI/NVIDIA/20261019/` | Sí | Snapshots menú/HUD/cocina/mercado/personal/misiones/teléfono en 16:9 y 20:9. |
| 9 | `VDC-CITY-001-NV` | `ENCOLADA` | evidencia `QA/City/NVIDIA/20261019/` | Sí | Plaza→puerta→mesa→salida, corredor libre, una sola capa urbana, sin afirmar 45 fachadas. |
| 10 | `VDC-PERF-001-NV` | `ENCOLADA` | evidencia `QA/Performance/NVIDIA/20261019/` | Sí | 30 NPC, 10 estaciones, p50/p5 FPS, memoria, GC, CPU y escena usada. |
| 11 | `VDC-ANDROID-PRE-001-NV` | `ENCOLADA` | reporte/build fuera de Assets + evidencia | Sí | Preflight SDK/JDK/identificador; APK solo si compila, hash y sin afirmar dispositivo no probado. |
| 12 | `VDC-FIX-BATCH-NV` | `BLOQUEADA_DIRECCION` | solo rutas listadas por futuros FAIL | Según bug | Correcciones visuales/gameplay una por una, test focal y captura posterior. |

## Cola OpenCode — tests, datos y robustez

| Orden | ID | Estado | Escritura permitida | Unity | Aceptación |
|---:|---|---|---|---|---|
| 1 | `VDC-WRK-QA-001` | `STANDBY_PLAN_APROBADO` | `ESTADO_OPENCODE.md`, evidencia `QA/Workers/Agente2/20261019/` | Después de NVIDIA | Friend contratado, receta viable, faltantes, ocupado, lleno, cancelar/despedir y liberar reservas. |
| 2 | `VDC-SAVE-FIXTURE-001-OC` | `ENCOLADA` | nuevo `SaveMigrationEditModeTests.cs` + fixtures QA | Sí, turno propio | Save actual/anterior, JSON truncado, backup, quests, helper, carrito, muebles; originales intactos. |
| 3 | `VDC-PHONE-TXN-001-OC` | `ENCOLADA` | nuevo test focal Phone, evidencia | Sí | Multiítem, cantidades, stock, saldo, rollback, UTC, compra única y roundtrip. |
| 4 | `VDC-RECIPE-DATA-001-OC` | `RESERVADA_EN_CURSO` | informe `QA/Data/OpenCode/20261019/` | No | 108 recetas: IDs, arte, estación, ingredientes, desbloqueo, precio, duplicados y salidas. |
| 5 | `VDC-ECON-TXN-001-OC` | `ENCOLADA` | nuevo test focal Economy/Vendor, evidencia | Sí | Fondos, stock 0, doble tap, overflow, restock UTC e idempotencia. |
| 6 | `VDC-NAR-QA-001-OC` | `ENCOLADA` | evidencia `QA/Narrativa/OpenCode/Play/` | Sí | P1–P9: 7 comerciantes, orden 01→02→03, actitud, relación, save/load y recompensa única. |
| 7 | `VDC-CLEAN-AUDIT-001-OC` | `ENCOLADA` | informe, sin borrar | No | Clasificar `.bak`, duplicados TestVicuna, temporales, metas huérfanas y propuesta reversible. |
| 8 | `VDC-AUDIO-AUDIT-001-OC` | `ENCOLADA` | informe `QA/Audio/OpenCode/` | No | Inventario, licencias, loops, referencias rotas y cobertura de eventos esenciales. |
| 9 | `VDC-LEGAL-001-OC` | `ENCOLADA` | manifiesto documental | No | Fuente/licencia/consentimiento por asset o estado pendiente; sin inventar permisos. |
| 10 | `VDC-RELEASE-CONFIG-001-OC` | `ENCOLADA` | informe, ProjectSettings lectura | No | company, bundle IDs, versión, iconos, escenas, arquitecturas y secretos; no modificar aún. |
| 11 | `VDC-COVERAGE-001-OC` | `ENCOLADA` | matriz documental | No | Sistemas→tests→evidencia→huecos; priorizar C0/C1 y eliminar afirmaciones 100% sin respaldo. |
| 12 | `VDC-FIX-BATCH-OC` | `BLOQUEADA_DIRECCION` | solo rutas listadas por futuros FAIL | Según bug | Correcciones de save/datos/transacciones una por una con regresión nueva. |

## Secuencia inmediata

1. NVIDIA ejecuta `VDC-NV-REG-001` sin Unity ni producto.
2. OpenCode prepara casos de `VDC-WRK-QA-001` sin modificar C#.
3. NVIDIA reserva Unity y ejecuta `VDC-BUG-CUST-001-VISUAL`.
4. NVIDIA libera Unity; OpenCode lo reserva para `VDC-WRK-QA-001`.
5. Ambos entregan en sus bitácoras exclusivas. Dirección revisa y activa solo la siguiente tarjeta de cada cola.
6. OpenCode toma después `VDC-ORD-002-OC`; NVIDIA toma `VDC-ORD-004-NV` cuando termine la revisión visual y exista baseline del test.
7. NVIDIA puede subdelegar desde ahora `VDC-ORD-006-DEL` y `VDC-ORD-008-DEL` a agentes distintos, escribiendo solo `Documentation/DesignProposals/<ID>/`, sin Unity ni producto.
8. Tras P0 de pedidos se retoma `VDC-COOK-001-NV` / `VDC-SAVE-FIXTURE-001-OC`, salvo FAIL más severo.

**Revisión de dirección 05:58Z:** NVIDIA tiene avance previo verificable pero no entrega final; OpenCode tiene plan del helper aprobado en standby y puede cerrar `VDC-RECIPE-DATA-001-OC` en solo lectura. Detalle y correcciones en `REVISION_ENTREGAS_NVIDIA_OPENCODE_20261019.md`.

No hay commit/push autorizado.
