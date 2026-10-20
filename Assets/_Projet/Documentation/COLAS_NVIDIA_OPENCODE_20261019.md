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
| 2 | `VDC-BUG-CUST-001-VISUAL` | `CERRADA_POR_DIRECCION` | evidencia `QA/Customers/Codex/20261019/VisualBubble/` | Sí, completado | 3 Friends, 9 frames por personaje, 16:9/20:9, plato/nombres/paciencia y separación real sobre la cabeza: PASS. |
| 3 | `VDC-COOK-001-NV` | `ACEPTADA_TECNICA_DIRECCION` | evidencia `QA/RestaurantCore/Codex/20261019/` | Completado | 10 ciclos, consumo exacto, mostrador y Play real; visual CookStationUI pasa a `VDC-UI-001-NV`. |
| 4 | `VDC-SERVICE-001-NV` | `ACEPTADA_TECNICA_DIRECCION` | evidencia `QA/RestaurantCore/Codex/20261019/` | Completado | 10 servicios, pago único, suciedad/limpieza y Play helper 6/6 PASS. |
| 5 | `VDC-PARTY-001-NV` | `ACEPTADA_TECNICA_DIRECCION` | evidencia `QA/RestaurantCore/Codex/20261019/` | Completado | 100 ciclos grupos 1–4 y cancelación atómica; visual de capacidades queda en Play final. |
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
| 1 | `VDC-WRK-QA-001` | `ACEPTADA_DIRECCION` | evidencia `QA/Workers/Codex/20261019/Runtime/` | Completado | Obligatorios C0/C1/C2/C3/C7/C8: 6/6 PASS, 0 errores, Friend real y reservas liberadas. |
| 2 | `VDC-SAVE-FIXTURE-001-OC` | `ACEPTADA_DIRECCION` | `SaveMigrationEditModeTests.cs` + evidencia de dirección | Completado | Suite focal 11/11 PASS; suite EditMode completa 35/35 PASS; save real aislado. |
| 3 | `VDC-PHONE-TXN-001-OC` | `ACEPTADA_DIRECCION` | `PhoneCheckoutTransactionEditModeTests.cs`, bloqueo en `PhoneShopService.cs` y evidencia Codex | Completado | 8/8 focal y 43/43 global PASS; doble confirmación reentrante corregida, rollback total y save real intacto. |
| 4 | `VDC-RECIPE-DATA-001-OC` | `ACEPTADA_DIRECCION` | informe `QA/Data/OpenCode/20261019/` | No | Repetición independiente: 108 recetas, 0 errores, 33 advertencias y 31 informativos; coincide con OpenCode. |
| 5 | `VDC-ECON-TXN-001-OC` | `ENCOLADA` | nuevo test focal Economy/Vendor, evidencia | Sí | Fondos, stock 0, doble tap, overflow, restock UTC e idempotencia. |
| 6 | `VDC-NAR-QA-001-OC` | `ENCOLADA` | evidencia `QA/Narrativa/OpenCode/Play/` | Sí | P1–P9: 7 comerciantes, orden 01→02→03, actitud, relación, save/load y recompensa única. |
| 7 | `VDC-CLEAN-AUDIT-001-OC` | `ACEPTADA_DIRECCION` | informe, sin borrar | Completado | Auditoría reproducible aceptada: 10 temporales clasificados, 10.878 metas sin faltantes/huérfanos/duplicados y propuesta reversible. No cierra `VDC-CLEAN-001`; no se autorizó borrar. |
| 8 | `VDC-AUDIO-AUDIT-001-OC` | `ENCOLADA` | informe `QA/Audio/OpenCode/` | No | Inventario, licencias, loops, referencias rotas y cobertura de eventos esenciales. |
| 9 | `VDC-LEGAL-001-OC` | `ENCOLADA` | manifiesto documental | No | Fuente/licencia/consentimiento por asset o estado pendiente; sin inventar permisos. |
| 10 | `VDC-RELEASE-CONFIG-001-OC` | `ACEPTADA_DIRECCION` | informe, ProjectSettings lectura | Completado | 28 hallazgos verificables; release 1.0 `NO LISTO`, sin alterar configuración. Identidad, IDs, iconos, firma, backend y Android quedan en `VDC-BUILD-002`/`VDC-ANDROID-001`. |
| 11 | `VDC-COVERAGE-001-OC` | `ENCOLADA` | matriz documental | No | Sistemas→tests→evidencia→huecos; priorizar C0/C1 y eliminar afirmaciones 100% sin respaldo. |
| 12 | `VDC-FIX-BATCH-OC` | `BLOQUEADA_DIRECCION` | solo rutas listadas por futuros FAIL | Según bug | Correcciones de save/datos/transacciones una por una con regresión nueva. |

## Secuencia inmediata

1. Dirección cerró `VDC-ORD-002-OC`, `VDC-ORD-003-OC`, `VDC-ORD-004-NV` técnico y `VDC-ORD-009-OC`; evidencia en `QA/Orders/Codex/20261019/` y global 76/76 PASS.
2. `VDC-ORD-005-NV`, `VDC-ORD-010-NV` y `VDC-ORD-011-NV` tienen cierre técnico por dirección; NVIDIA no debe retomarlas. `VDC-ORD-016` conserva el Play/visual final y `VDC-UI-001-NV` los snapshots amplios.
3. OpenCode puede tomar `VDC-ORD-012-OC`; sus dependencias worker y proyección ya están aceptadas.
4. La pizarra de `VDC-ORD-010-NV` queda aceptada técnicamente; su revisión visual se integra en `VDC-ORD-016` para evitar otra implementación paralela.
5. NVIDIA completa `VDC-NV-REG-001` documentalmente; su revisión informada sigue sin evidencia local visible.
6. Dirección revisa cada entrega antes de activar correcciones o integración adicional.
7. Auditorías `VDC-CLEAN-AUDIT-001-OC` y `VDC-RELEASE-CONFIG-001-OC` aceptadas. `VDC-CLEAN-001` cierra como `ACEPTADA_TECNICA` por autorización del propietario (2026-10-20); la limpieza física queda separada en `VDC-CLEAN-002` `POR_TOMAR`. `VDC-BUILD-002` sigue abierto: auditar no equivale a configurar release.
8. Los diseños `VDC-ORD-006-DEL` y `VDC-ORD-008-DEL` siguen pendientes de revisión de dirección/propietario, sin tocar producto.
9. Tras la cadena P0 de pedidos se retoman cocina, servicio, grupos y construcción según la cola principal.

### Cierres directos de dirección — comandas

| ID | Estado | Evidencia |
|---|---|---|
| `VDC-ORD-002-OC` | `ACEPTADA_DIRECCION` | Lifecycle 9/9 PASS. |
| `VDC-ORD-003-OC` | `ACEPTADA_DIRECCION` | Proyección/IDs/paciencia dentro de focal 9/9 PASS. |
| `VDC-ORD-004-NV` | `ACEPTADA_TECNICA_DIRECCION` | Evento/ticket/timeout/entrega idempotentes; Play final pendiente en `VDC-ORD-016`. |
| `VDC-ORD-009-OC` | `ACEPTADA_DIRECCION` | Estados derivados, terminales y listener único dentro de focal 9/9 PASS. |

**Revisión de dirección 05:58Z:** NVIDIA tiene avance previo verificable pero no entrega final; OpenCode tiene plan del helper aprobado en standby y puede cerrar `VDC-RECIPE-DATA-001-OC` en solo lectura. Detalle y correcciones en `REVISION_ENTREGAS_NVIDIA_OPENCODE_20261019.md`.

No hay commit/push autorizado.
