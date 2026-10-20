# Distribución de expansión de mecánicas 2026

**Corte:** 19 de octubre de 2026  
**Fuente:** `Assets/_Drop/Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md`  
**Huella:** SHA-256 `EF5BFE9073AFEF00A274808931B61820C697CE340F946E7BADCB96DF10430155`, 40.248 bytes  
**Contenido fuente:** 14 mecánicas `MX-01..14`, 24 historias `VC-E01..24` y 22 pruebas `QA-E01..22`  
**Veredicto:** aceptado como propuesta de producto; no equivale a implementación ni Play Mode aprobado.

## 1. Decisión de dirección

No se crearán 24 tareas duplicadas. El documento desarrolla ideas que ya están representadas en las carteras `VDC-ATR-001..030` y `VDC-ORD-001..016`. Cada historia se enlaza a una tarjeta canónica; solo se crean siete tarjetas `VDC-EXP` para brechas que no tenían dueño concreto.

La secuencia obligatoria continúa siendo:

`bugs/reservas actuales -> VDC-ORD P0 comandas/paciencia -> expansión S02 -> contenido P1 -> contenido P2`.

## 2. Reconciliación de las 14 mecánicas

| Mecánica fuente | Tarjeta canónica | Tratamiento |
|---|---|---|
| `MX-01 La mesa recuerda` | `VDC-ATR-013` | Implementar memoria solo para IDs ficticios; no asociar biografías reales a Friends. |
| `MX-02 La comanda cuenta una historia` | `VDC-ORD-006-DEL`, `VDC-ORD-007-OC`, `VDC-ATR-012` | Reusar diálogo authored y momentos condicionados; sin segundo sistema de quests. |
| `MX-03 Rescate de servicio` | `VDC-EXP-001-NV` | Brecha nueva P0/P1: cambio/cancelación transaccional y limitada. |
| `MX-04 La pizarra del chef` | `VDC-ATR-019` | Concretar especial manual por turno, sin duplicar recomendación de `WorldClockManager`. |
| `MX-05 Preparar mise en place` | `VDC-ATR-021` | Planificador sugiere; cocinar conserva estaciones, tiempo, stock y rutas. |
| `MX-06 Cuaderno sin portada` | `VDC-ATR-011` | Cinco páginas iniciales, flags idempotentes y categorías editoriales. |
| `MX-07 La cuadra conversa` | `VDC-ATR-012` | Dos cruces iniciales sobre los siete comerciantes y quests reales. |
| `MX-08 Ayudante con oficio` | `VDC-ORD-012-OC`, `VDC-ATR-025` | Prioridad por ticket y política Repartir/Cocinar/Limpiar, sin magia. |
| `MX-09 Buen uso de cada ingrediente` | `VDC-ATR-020` | Frescura, recomendación y compost; nunca servir vencido. |
| `MX-10 El barrio opina` | `VDC-EXP-002-OC/NV` | Brecha nueva: reseñas derivadas del resumen real, sin segunda penalización. |
| `MX-11 Identidad de tu restaurante` | `VDC-ATR-017` | Títulos transparentes y reversibles; sin clase fija ni moneda. |
| `MX-12 Radio de la Villa` | `VDC-EXP-005-OC/NV` | Brecha nueva P2: titulares ficticios offline respaldados por flags. |
| `MX-13 Jornadas con carácter` | `VDC-ATR-028` | Reusar reloj/Frenesí y eventos opcionales; no manager duplicado. |
| `MX-14 Postales del primer local` | `VDC-ATR-011` | Primero representación liviana; captura de archivo/permiso Android queda opcional. |

## 3. Matriz de las 24 historias y responsables

| Historia | Estado real | Tarjeta(s) | Responsable principal | Verificador | Bloqueo |
|---|---|---|---|---|---|
| `VC-E01` bloqueo de receta | `PARCIAL` | `VDC-ORD-009-OC`, `VDC-ORD-010-NV` | OpenCode estado; NVIDIA UI | OpenCode + dirección | `VDC-ORD` P0 |
| `VC-E02` rescate de orden | `PROPUESTA` | `VDC-EXP-001-NV` | NVIDIA gameplay | OpenCode tests | `VC-E01` + ADR rescate |
| `VC-E03` resumen de turno | `PROPUESTA` | `VDC-ORD-015-OC`, `VDC-EXP-002-OC/NV` | OpenCode modelo; NVIDIA modal | dirección | tickets finales confiables |
| `VC-E04` tres habituales | `PROPUESTA` | `VDC-ATR-013` | OpenCode datos/save | NVIDIA Play | S02 + migración |
| `VC-E05` memoria en diálogo | `PROPUESTA` | `VDC-ATR-013`, `VDC-ORD-007-OC` | OpenCode | NVIDIA Play | `VC-E04` |
| `VC-E06` momentos de comanda | `PROPUESTA` | `VDC-ATR-012`, `VDC-ORD-006-DEL`, `VDC-ORD-007-OC` | delegado narrativo + OpenCode | NVIDIA Play | comandas estables |
| `VC-E07` especial del turno | `PROPUESTA` | `VDC-ATR-019` | OpenCode validación; NVIDIA UI | dirección | recetas auditadas |
| `VC-E08` preparación guiada | `PROPUESTA` | `VDC-ATR-021` | OpenCode planner; NVIDIA integración | QA independiente | `VC-E07`, cocina estable |
| `VC-E09` plato óptimo/QTE | `PROPUESTA` | `VDC-ATR-023` | NVIDIA interacción | OpenCode tests + dispositivo | calidad/maestría aprobadas |
| `VC-E10` aprovechar perecederos | `PARCIAL` | `VDC-ATR-020` | OpenCode lógica/datos | NVIDIA UI/Play | catálogo/frescura auditados |
| `VC-E11` huerta y once | `PROPUESTA` | `VDC-EXP-003-OC/NV` | OpenCode misión; NVIDIA Play | dirección | farming/reloj/save |
| `VC-E12` encargo cruzado | `PROPUESTA` | `VDC-ATR-012` | OpenCode quests/datos | NVIDIA Play | QA 7 comerciantes |
| `VC-E13` encontrar cuaderno | `PROPUESTA` | `VDC-ATR-011` | delegado narrativa + OpenCode | NVIDIA UI/Play | campaña CH01–03 |
| `VC-E14` cinco páginas | `PROPUESTA` | `VDC-ATR-011` | OpenCode flags/save | dirección | `VC-E13` |
| `VC-E15` decisión visible | `PROPUESTA` | `VDC-ATR-015`, `VDC-ATR-017` | delegado narrativa + OpenCode estado | NVIDIA Play | ADR narrativa |
| `VC-E16` prioridad helper | `PROPUESTA` | `VDC-ORD-012-OC`, `VDC-ATR-025` | OpenCode worker | NVIDIA Play | `VDC-WRK-QA-001` |
| `VC-E17` motivo de bloqueo helper | `PROPUESTA` | `VDC-ATR-025` | OpenCode causa; NVIDIA UI | dirección | `VC-E16` |
| `VC-E18` reseña de servicio | `PROPUESTA` | `VDC-EXP-002-OC/NV` | OpenCode selección; NVIDIA teléfono/modal | dirección | `VC-E03` |
| `VC-E19` visita de vecino | `PROPUESTA` | `VDC-EXP-004-OC/NV` | OpenCode reglas; NVIDIA escena | dirección visual | NPC autorizados |
| `VC-E20` encargo offline | `PROPUESTA` | `VDC-PHONE-002` | OpenCode servicio/datos; NVIDIA UI | QA teléfono | quests/teléfono estables |
| `VC-E21` radio local | `PROPUESTA` | `VDC-EXP-005-OC/NV` | OpenCode flags; NVIDIA presentación | audio/legal | `VC-E03` |
| `VC-E22` once temática | `PROPUESTA` | `VDC-ATR-028` | OpenCode evento; NVIDIA Play/visual | dirección | calendario/menu viable |
| `VC-E23` estilo del local | `PROPUESTA` | `VDC-ATR-017` | OpenCode evaluador | NVIDIA UI | métricas/save aprobados |
| `VC-E24` primera/última postal | `PROPUESTA` | `VDC-ATR-011` | OpenCode snapshot liviano; NVIDIA UI | Android si hay foto | Build estable |

## 4. Siete brechas nuevas

### `VDC-EXP-001-NV` — Rescate transaccional de servicio

- **Estado:** `BLOQUEADA_ORD_P0`; prioridad P0/P1.
- **Responsable:** NVIDIA; OpenCode escribe tests en archivo separado.
- **Rutas al activarse:** integración exacta de pedido/mesa/UI bajo reserva; no `SaveData`.
- **Aceptación:** explicar bloqueo real; cancelar o cambiar solo el comensal señalado; liberar reservas una vez; no restaurar paciencia gratis; último ticket es el único entregable; cero doble saldo/XP/reputación.
- **Pruebas:** sin stock, tienda cerrada, grupo de tres, dos recetas iguales, helper en ruta y abandono concurrente.

### `VDC-EXP-002-OC/NV` — Resumen y reseñas del turno

- **Estado:** `BLOQUEADA_ORD_P0`; prioridad P0/P1.
- **Responsable:** OpenCode crea `ShiftSummaryService`/selección authored y tests; NVIDIA integra modal/teléfono y Play Mode.
- **Aceptación:** servidos, abandonados y promedio proceden de tickets finales; cero pedidos produce resumen válido; máximo tres reseñas; ninguna modifica economía/reputación; cerrar/reabrir no duplica.
- **Dependencias:** `VDC-ORD-015-OC`, corpus `VDC-EXP-006-DEL`.

### `VDC-EXP-003-OC/NV` — Cadena huerta → cosecha → once

- **Estado:** `P2_ENCOLADA`.
- **Responsable:** OpenCode diseña quest/data y UTC tests; NVIDIA verifica farming, cocina y servicio en Play Mode.
- **Aceptación:** ruta realizable, alternativa inicial sin espera excesiva, ingrediente/receta reales, reanudación UTC y premio único.
- **Dependencias:** farming/save estables, `VDC-ATR-019`, QA narrativa mercante.

### `VDC-EXP-004-OC/NV` — Visita autorizada de vecino

- **Estado:** `P2_ENCOLADA`.
- **Responsable:** OpenCode define reglas/rol; NVIDIA integra aparición y valida escena.
- **Aceptación:** NPC autorizado, nunca convertido por defecto en `CustomerSO`, cero duplicados, visita omisible y restaurante funcional si no ocurre.
- **Dependencias:** arte oficial de comerciantes, pool/roles validados y contenido `VDC-EXP-006-DEL`.

### `VDC-EXP-005-OC/NV` — Titulares offline de Radio de la Villa

- **Estado:** `P2_ENCOLADA`.
- **Responsable:** OpenCode enlaza flags y anti-repeat; NVIDIA integra UI/audio autorizado.
- **Aceptación:** solo hechos confirmados por partida, texto ficticio etiquetado, sin streaming ni emisora real, no interrumpe controles y funciona sin internet/Spotify.
- **Dependencias:** resumen/quests, auditoría de audio y contenido `VDC-EXP-006-DEL`.

### `VDC-EXP-006-DEL` — Paquete narrativo de expansión

- **Estado:** `ENTREGADA (diseño delegado completado, revisión dirección/propietario pendiente)`; no usa Unity.
- **Escritura:** únicamente `Documentation/DesignProposals/VDC-EXP-006/`.
- **Contenido:** tres clientes ficticios seguros, seis momentos de comanda, cinco páginas de cuaderno, dos encargos cruzados, doce reseñas, seis mensajes y ocho titulares de radio.
- **Aceptación:** es-CL natural, variables reales, categorías `FICTION/DOCUMENTED`, sin biografías de Friends ni hechos patrimoniales inventados; cada línea enlaza requirementID y condición.

### `VDC-EXP-007-DEL` — Paquete UX de expansión

- **Estado:** `ENTREGADA (diseño delegado completado, revisión dirección/propietario pendiente)`; no usa Unity.
- **Escritura:** únicamente `Documentation/DesignProposals/VDC-EXP-007/` y mockups nuevos.
- **Contenido:** rescate de pedido, resumen/reseñas, especial del turno, mise en place, cuaderno, mensaje, radio y postal en 16:9/20:9.
- **Aceptación:** flujo compacto, safe area, botones 44–48 px, texto legible, cierre claro, sin pantalla gigante por mecánica ni reemplazo de arte original.

## 5. Cola por agente después del trabajo ya activo

### OpenCode

1. Terminar `VDC-WRK-QA-001` sin corregir producto.
2. Ejecutar `VDC-ORD-002-OC` y la cadena P0 de comandas asignada.
3. S02: `VDC-ORD-015-OC` → parte OpenCode de `VDC-EXP-002-OC/NV`.
4. S03: `VDC-ATR-013` (memoria ficticia) → `VDC-ATR-019` (especial manual).
5. S04: `VDC-ORD-012-OC`/`VDC-ATR-025` → `VDC-ATR-021`.
6. S05: `VDC-ATR-011` → `VDC-ATR-012`.
7. S06: `VDC-PHONE-002` → parte OpenCode de `VDC-EXP-005-OC/NV`.
8. P2: `VDC-EXP-003`, `004`, `VDC-ATR-017`, `020`, `028` según gates.

### NVIDIA

1. Terminar `VDC-NV-REG-001` y `VDC-BUG-CUST-001-VISUAL`.
2. Ejecutar la cadena `VDC-ORD` P0 asignada.
3. S02: `VDC-EXP-001-NV` → UI/Play de `VDC-EXP-002-OC/NV`.
4. S03: Play/UI de `VDC-ATR-013` → `VDC-ATR-019`.
5. S04: Play/UI de helper/prioridades → mise en place.
6. S05: UI/Play del cuaderno y dos encargos cruzados.
7. S06: teléfono/reseñas/radio offline.
8. P2: once temática, identidad, visitas y postales.

### Delegados de NVIDIA

- `VDC-EXP-006-DEL` y `VDC-EXP-007-DEL` pueden prepararse ahora en paralelo, después de registrar agente, brief y rutas en `ESTADO_NVIDIA.md`.
- Los delegados no editan C#, Resources, escenas, prefabs, saves ni assets originales; tampoco toman Unity.
- NVIDIA entrega el material; dirección revisa consistencia y el propietario aprueba narrativa/visual antes de integrar.

## 6. Gates y prueba

| Gate | Debe demostrar |
|---|---|
| S01 | Épica `VDC-ORD` P0: 10 ciclos, grupos, contador, cancelación y cero doble cobro. |
| S02 | Pedido bloqueado recuperable, resumen correcto con cero/diversos pedidos y tres reseñas sin recompensa adicional. |
| S03 | Tres visitas del mismo ID ficticio sin contaminar pool y especial producible/cancelable. |
| S04 | Helper con política y causa de bloqueo, mise en place real y regresión E1–E8. |
| S05 | Cinco páginas idempotentes y dos quests cruzadas con save/load. |
| S06 | Mensajes/reseñas/radio offline sin callbacks o notificaciones duplicadas. |
| S07 | Identidad/jornada/postal opcionales; ignorarlos nunca bloquea cocina. |

La matriz `QA-E01..22` del documento fuente se ejecuta dentro de las tarjetas canónicas correspondientes. Cada resultado se publica `PASS`, `FAIL` o `NOT_RUN`; una inspección estática no sustituye Play Mode.

No hay commit/push autorizado.
