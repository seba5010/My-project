# Villa del Chef — Tareas pendientes consolidadas

**Corte:** 20 de octubre de 2026  
**Autoridad:** dirección del proyecto  
**Fuente principal:** `BACKLOG_MAESTRO_ACTIVO.md`  
**Objetivo:** disponer de un único archivo operativo con todo el trabajo todavía no aceptado para terminar Villa del Chef.

## Reglas de uso

1. Una tarea se considera terminada cuando existe evidencia registrada y su estado pasa a `ACEPTADA` o `ACEPTADA_TECNICA`. La dirección puede delegar el cambio de estado a un agente cuando otra IA se cae o no puede cerrar; la autorización debe quedar registrada en `AI_SESSION_LOG.md` y no permite autoaceptar release 1.0 ni commit/push.
2. `BLOQUEADA` significa que depende de otra tarea; no significa que esté terminada.
3. Las propuestas `VDC-ATR` no autorizan cambios de producto hasta ser activadas por dirección.
4. No hacer commit ni push sin autorización expresa del propietario.
5. Un solo agente puede controlar Unity sobre este clon. Registrar PID, comando, espera, resultado y liberación.
6. Los hallazgos del Word del propietario se reconciliarán contra estas tarjetas: se corrige una existente o se crea una nueva, sin duplicados.

## Resumen

| Grupo | Cantidad | Estado general |
|---|---:|---|
| Pendientes activas para 1.0 | 47 | Por tomar, bloqueadas o entregadas parcialmente |
| Propuestas de atractivo | 30 | `PROPUESTA_ENCOLADA` |
| Poslanzamiento excluido de 1.0 | 3 | No bloquea la versión 1.0 |

## 1. Integración y verdad del repositorio

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 1 | `VDC-NV-REG-001` | P0 | `POR_TOMAR` | Regularizar las entregas atribuidas a NVIDIA. | IDs, archivos, comandos y evidencia local verificable. |
| 2 | `VDC-QA-AMBIENT-001` | P0 | `POR_TOMAR` | Ejecutar las 59 pruebas ambientales y revisar Belial/Friends. | 59/59 o fallos exactos; pies, identidad, orientación y suelo documentados. |
| 3 | `VDC-CLEAN-002` | P1 | `POR_TOMAR` | Ejecutar la limpieza reversible ya auditada en `VDC-CLEAN-001` (`ACEPTADA_TECNICA`). | Resolver temporales, escenas TestVicuna rotas, `creado/` y explicar todo `git status`; no borrar sin revisión. |

## 2. Puerta G1 — Primer servicio completo

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 4 | `VDC-NAR-QA-001` | P0 | `POR_TOMAR` | Ejecutar narrativa P1–P9 con siete comerciantes. | Orden, actitud, relación, capítulos, save/load y recompensa única. |
| 5 | `VDC-G1-001` | P0 | `EN_AVANCE_DIRECCION` | Boot→menú→prólogo→abrir→comprar→cocinar→servir→cobrar→limpiar→cerrar→guardar→continuar. | Video/capturas, consola, save antes/después y cero C0/C1. |
| 6 | `VDC-ANDROID-001` | P0 | `BLOQUEADA` | Crear APK Development y probarla en dispositivo físico. | Hash, modelo/OS, touch, pinch, pausa, back, safe area, save y recorrido G1. |

## 3. Pedidos, narrativa contextual y paciencia

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 7 | `VDC-ORD-001` | P0 | `POR_TOMAR` | Aprobar ADR de persistencia, grupos, helper, paciencia y ubicación UI. | Decisiones canónicas escritas y aprobadas. |
| 8 | `VDC-ORD-006-DEL` | P0 | `REVISION_PENDIENTE` | Revisar y aprobar el corpus narrativo es-CL ya entregado. | Texto aprobado por evento, arquetipo, receta y franja. |
| 9 | `VDC-ORD-007-OC` | P1 | `BLOQUEADA` | Integrar presentador contextual y anti-repetición. | Receta exacta, prioridad narrativa y umbrales emitidos una sola vez. |
| 10 | `VDC-ORD-008-DEL` | P0 | `REVISION_PENDIENTE` | Revisar mockups de burbuja y pizarra entregados. | Desktop/portrait, accesibilidad y coherencia con arte existente. |
| 11 | `VDC-ORD-012-OC` | P1 | `POR_TOMAR` | Priorizar tickets del helper por urgencia y viabilidad. | Sin doble cocina, starvation ni órdenes zombis. |
| 12 | `VDC-ORD-013-OC` | P0 | `BLOQUEADA_ADR` | Definir carga/legacy de clientes, tickets, platos y pagos. | Cero duplicados tras cargar o migrar. |
| 13 | `VDC-ORD-014-NV` | P1 | `BLOQUEADA` | Tutorial de primera visita con dos mesas. | No detener simulación ni alterar reglas reales. |
| 14 | `VDC-ORD-015-OC` | P2 | `BLOQUEADA` | Resumen diario derivado de tickets concluidos. | No mezclar tickets activos ni datos personales. |
| 15 | `VDC-ORD-016` | P0 | `BLOQUEADA_IMPLEMENTACION` | Ejecutar QA-01..18 en Play Mode. | XML/log, capturas 16:9/20:9 y PASS/FAIL/NOT_RUN por caso. |

## 4. Expansión de mecánicas

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 16 | `VDC-EXP-001-NV` | P0/P1 | `BLOQUEADA` | Rescate, cambio o cancelación transaccional del servicio. | Sin duplicar paciencia, reservas ni recompensas. |
| 17 | `VDC-EXP-002-OC/NV` | P0/P1 | `BLOQUEADA` | Resumen de turno y máximo tres reseñas. | Derivado de tickets reales, sin segunda penalización económica. |
| 18 | `VDC-EXP-003-OC/NV` | P2 | `BLOQUEADA` | Cadena huerta→cosecha→once. | Ruta realizable, UTC/save y premio único. |
| 19 | `VDC-EXP-004-OC/NV` | P2 | `BLOQUEADA` | Visita autorizada de un vecino. | NPC oficial, omisible y nunca convertido automáticamente en cliente. |
| 20 | `VDC-EXP-005-OC/NV` | P2 | `BLOQUEADA` | Titulares ficticios de Radio Villa offline. | Flags reales, etiqueta de ficción y cero streaming. |
| 21 | `VDC-EXP-006-DEL` | P1 | `REVISION_PENDIENTE` | Revisar el paquete narrativo de expansión entregado. | Seguridad editorial, variables reales y aprobación del propietario. |
| 22 | `VDC-EXP-007-DEL` | P1 | `REVISION_PENDIENTE` | Revisar el paquete UX de expansión entregado. | 16:9/20:9, safe area y arte original preservado. |

## 5. Alpha G2 — Restaurante y Vicuña

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 23 | `VDC-CITY-001` | P0 | `POR_TOMAR` | Implantar cuadra, norte, frente y acceso. | Corredor libre y `build45POIMap=false`. |
| 24 | `VDC-ART-CW02-001` | P0 | `POR_TOMAR` | Mejorar torre Bauer y memorial en variantes nuevas. | Comparativas y aprobación visual; no sobrescribir originales. |
| 25 | `VDC-CITY-002` | P0 | `BLOQUEADA` | Validar plaza→puerta→mesa→servicio→salida. | Capturas, video, consola y corredor navegable. |
| 26 | `VDC-BUILD-001` | P1 | `POR_TOMAR` | Probar colocación, movimiento, rotación, venta y recarga. | 100 muebles, cuatro orientaciones, rutas y estaciones preservadas. |
| 27 | `VDC-VENDOR-001` | P1 | `POR_TOMAR` | Probar siete catálogos de comerciantes. | Restock UTC, nivel, doble toque, stock, fondos e idempotencia. |
| 28 | `VDC-UI-001` | P1 | `POR_TOMAR` | QA visual de todas las pantallas. | Snapshots 16:9/20:9, safe area, contraste y textos; corregir prompt invisible del menú. |
| 29 | `VDC-NPC-ART-001` | P1 | `POR_TOMAR` | Crear/validar arte oficial de siete comerciantes. | Sin Friends reciclados ni dummies; mundo y retrato coherentes. |
| 30 | `VDC-G2-001` | P1 | `BLOQUEADA` | Certificar alpha durante 30 minutos. | Cocina, grupos, helper, vendedores, construcción, narrativa y save sin C0/C1. |

## 6. Contenido para beta

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 31 | `VDC-RECIPES-001` | P1 | `POR_TOMAR` | Auditar las 108 recetas jugables. | Duplicados, estación, arte, precio, desbloqueo y 10 cadenas jugadas. |
| 32 | `VDC-BALANCE-001` | P1 | `POR_TOMAR` | Simular economía a 10/30/60 minutos. | Costos, porciones, XP, reputación y exploits documentados. |
| 33 | `VDC-MIRACLES-001` | P1 | `POR_TOMAR` | Implementar o retirar formalmente Milagros. | Alcance aprobado, cooldown, fatiga, persistencia y pruebas. |
| 34 | `VDC-SEASONS-001` | P1 | `POR_TOMAR` | Implementar o recortar calendario y eventos. | Datos offline, UTC, restaurante cerrado y premios únicos. |
| 35 | `VDC-NARRATIVE-002` | P1 | `POR_TOMAR` | Definir la campaña completa 1.0. | Capítulos, objetivos, flags, recompensas, final y sandbox. |
| 36 | `VDC-PHONE-002` | P1 | `POR_TOMAR` | Completar el alcance offline del teléfono. | Paquetes, notificaciones y perfil/social sin OAuth falso. |
| 37 | `VDC-RECIPE-GIFT-001` | P2 | `POR_TOMAR` | Implementar o diferir fichas culinarias. | Datos aprobados, permisos y exportación PNG/PDF probada. |
| 38 | `VDC-AUDIO-001` | P1 | `POR_TOMAR` | Auditar y completar música/SFX esenciales. | Licencias, loops, volumen, pausa y dispositivo. |
| 39 | `VDC-CONTENT-QA-001` | P1 | `BLOQUEADA` | Jugar campaña/contenido durante 60 minutos. | Onboarding ≤10 minutos y contenido accesible sin bloqueos. |

## 7. Hardening y release

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 40 | `VDC-PERF-001` | P1 | `POR_TOMAR` | Perfilar escena densa en gama baja/media. | 30 NPC, 10 estaciones, FPS p50/p5, CPU, memoria, GC y draw calls. |
| 41 | `VDC-SAVE-002` | P1 | `POR_TOMAR` | Pruebas adversariales de guardado. | Corte, backup, almacenamiento limitado, pausa y actualización sin pérdida. |
| 42 | `VDC-BUILD-002` | P1 | `POR_TOMAR` | Configurar build Release real. | Company, IDs, versión, iconos, clon limpio y cero dependencia Editor-only. |
| 43 | `VDC-LEGAL-001` | P1 | `POR_TOMAR` | Crear manifiesto legal y de licencias. | Fuente/licencia/consentimiento por asset, créditos y privacidad offline. |
| 44 | `VDC-QA-BETA-001` | P1 | `BLOQUEADA` | Regresión completa PC y Android. | Nueva partida y save migrado; cero C0/C1. |
| 45 | `VDC-RC-001` | P2 | `BLOQUEADA` | Congelar candidata 1.0. | Versión, changelog, manual, hashes y respaldo. |
| 46 | `VDC-OWNER-001` | P2 | `BLOQUEADA` | Obtener aprobación final del propietario. | Aprobación escrita de arte, UI, campaña y build candidata. |
| 47 | `VDC-RELEASE-001` | P2 | `BLOQUEADA` | Entregar Villa del Chef 1.0. | QA aprobado; commit/push/publicación solo con autorización expresa. |

## 8. Cartera de atractivo — propuestas pendientes

Estas 30 propuestas no bloquean G1. Se activarán en orden cuando el núcleo y las puertas de calidad correspondientes estén estables.

| Nº | ID | P | Propuesta | Dependencia principal |
|---:|---|---:|---|---|
| 48 | `VDC-ATR-001` | P0 | Contrato canónico de campaña | Aprobación del propietario |
| 49 | `VDC-ATR-002` | P0 | Director de historia reanudable | `VDC-ATR-001`, save |
| 50 | `VDC-ATR-003` | P1 | CH01–CH02: primer fuego | G1 e historia |
| 51 | `VDC-ATR-004` | P1 | CH03: ingrediente faltante | Vendedores |
| 52 | `VDC-ATR-005` | P1 | CH04: helper Friend | Helper validado |
| 53 | `VDC-ATR-006` | P1 | CH05–CH06: memoria y Frenesí | Cocina/servicio |
| 54 | `VDC-ATR-007` | P1 | CH07–CH08: local y Valle | Construcción/recetas |
| 55 | `VDC-ATR-008` | P1 | CH09–CH10: fiesta y maestría | Temporadas/balance |
| 56 | `VDC-ATR-009` | P1 | CH11: elección de crecimiento | Construcción/balance |
| 57 | `VDC-ATR-010` | P1 | CH12: final y sandbox | Capítulos anteriores |
| 58 | `VDC-ATR-011` | P1 | Libro de la Villa | Historia persistente |
| 59 | `VDC-ATR-012` | P1 | Historias cruzadas | QA narrativa |
| 60 | `VDC-ATR-013` | P1 | Clientes habituales | Servicio estable |
| 61 | `VDC-ATR-014` | P1 | Microarco del helper | Helper validado |
| 62 | `VDC-ATR-015` | P1 | Actitudes con consecuencias | ADR narrativa |
| 63 | `VDC-ATR-016` | P1 | Confianza 4–10 | Relaciones/balance |
| 64 | `VDC-ATR-017` | P1 | Identidad del restaurante | Campaña avanzada |
| 65 | `VDC-ATR-018` | P1 | Recuperación de errores | Servicio estable |
| 66 | `VDC-ATR-019` | P1 | Especial del día | Recetas/balance |
| 67 | `VDC-ATR-020` | P1 | Frescura y aprovechamiento | Conservación |
| 68 | `VDC-ATR-021` | P1 | Mise en place previa | Cocina/despensa |
| 69 | `VDC-ATR-022` | P1 | Calidad consistente | Maestría/balance |
| 70 | `VDC-ATR-023` | P2 | QTE Estrella Dorada opcional | Calidad/UI |
| 71 | `VDC-ATR-024` | P1 | Ambiente y comodidad | Construcción/balance |
| 72 | `VDC-ATR-025` | P1 | Prioridades del equipo | Helper validado |
| 73 | `VDC-ATR-026` | P1 | Reservas del barrio | Servicio/teléfono |
| 74 | `VDC-ATR-027` | P1 | Ritmos y arquetipos de demanda | Reloj/clientes |
| 75 | `VDC-ATR-028` | P1 | Calendario vecinal | Temporadas/menú |
| 76 | `VDC-ATR-029` | P1 | Milagros cotidianos | Milagros/balance |
| 77 | `VDC-ATR-030` | P1 | Encargos de modo libre | Final/balance |

## 9. Poslanzamiento — no bloquea 1.0

| ID | Estado | Alcance |
|---|---|---|
| `VDC-WORLD-POST-001` | `DESCARTADA_DE_1_0` | Vicuña completa, barrios y 45 puntos de interés jugables. |
| `VDC-MP-POST-001` | `DESCARTADA_DE_1_0` | Cooperativo, visitas y Chef VS Chef. |
| `VDC-SOCIAL-POST-001` | `DESCARTADA_DE_1_0` | Amigos online, chat, OAuth y servicios conectados. |

## 10. Incorporación del Word de problemas del propietario

Cuando se adjunte el Word, cada observación se incorporará aquí con el siguiente procedimiento:

| Campo | Registro requerido |
|---|---|
| Hallazgo | Descripción exacta observada por el propietario |
| Evidencia | Página del Word, captura y contexto de reproducción |
| Severidad | C0 bloqueante, C1 alta, C2 media o C3 baja |
| Sistema | UI, cliente, cocina, construcción, narrativa, arte, audio, save, Android, etc. |
| Tarjeta relacionada | ID existente al que corresponde |
| Decisión | Ampliar tarjeta existente o crear nuevo ID |
| Criterio de aceptación | Resultado visible y prueba requerida |
| Estado | `POR_TOMAR`, `RESERVADA`, `EN_IMPLEMENTACION`, `ENTREGADA_PARA_REVISION`, `ACEPTADA_TECNICA` o `ACEPTADA` |

### Registro de hallazgos del Word

| Nº | Página | Hallazgo | Severidad | Tarjeta | Decisión | Estado |
|---:|---:|---|---|---|---|---|
| — | — | Pendiente de recibir el documento | — | — | — | `ESPERANDO_WORD` |

## Orden recomendado inmediato

1. Terminar `VDC-G1-001`.
2. Ejecutar `VDC-QA-AMBIENT-001` y `VDC-NAR-QA-001`.
3. Cerrar `VDC-CLEAN-002` de forma reversible; `VDC-CLEAN-001` ya está `ACEPTADA_TECNICA`.
4. Ejecutar `VDC-ORD-016` y `VDC-UI-001`.
5. Completar vendedores, construcción y ciudad para `VDC-G2-001`.
6. Cerrar contenido/balance y luego hardening, Android y release.

