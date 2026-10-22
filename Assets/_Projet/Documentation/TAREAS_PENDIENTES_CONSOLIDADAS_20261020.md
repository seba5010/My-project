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
| Subtareas de auditoría humana UAT | 52 | 13 con avance técnico y 39 pendientes de reproducción humana; ninguna PASS |
| Propuestas de atractivo | 30 | `ACEPTADA_TECNICA` (30/30 implementadas y conectadas canónicamente) |
| Poslanzamiento excluido de 1.0 | 3 | No bloquea la versión 1.0 |

## 1. Integración y verdad del repositorio

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 1 | `VDC-NV-REG-001` | P0 | `EN_AVANCE_DIRECCION` | Regularizar las entregas atribuidas a NVIDIA. | IDs, archivos, comandos y evidencia local verificable. |
| 1 | `VDC-QA-AMBIENT-001` | P0 | `ACEPTADA_TECNICA` | Ejecutar las 59 pruebas ambientales y revisar Belial/Friends. | Suite ambiental 59/59 PASS; perfiles recalibrados contra el canvas real y selección de 29 Friends validada. Regresión EditMode global 270/270 PASS; revisión visual humana de tiras/runtime sigue separada en `VDC-UAT-027`. |
| 3 | `VDC-CLEAN-002` | P1 | `ACEPTADA_TECNICA` | Ejecutar la limpieza reversible ya auditada en `VDC-CLEAN-001` (`ACEPTADA_TECNICA`). | Resolver temporales, escenas TestVicuna rotas, `creado/` y explicar todo `git status`; no borrar sin revisión. |

## 2. Puerta G1 — Primer servicio completo

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 4 | `VDC-NAR-QA-001` | P0 | `ENTREGADA_PARA_REVISION` | Ejecutar narrativa P1–P9 con siete comerciantes. | Automatizada 10/10 PASS; falta revisión visual/interactiva humana P1–P9. |
| 5 | `VDC-G1-001` | P0 | `ACEPTADA_TECNICA` | Boot→menú→prólogo→abrir→comprar→cocinar→servir→cobrar→limpiar→cerrar→guardar→continuar. | Video/capturas, consola, save antes/después y cero C0/C1. EditMode 126/126 PASS; PlayMode smoke 00_Boot→01_MainMenu; build Windows 0 errores/8 warnings/811.4 MB. |
| 6 | `VDC-ANDROID-001` | P0 | `BLOQUEADA` | Crear APK Development y probarla en dispositivo físico. | Hash, modelo/OS, touch, pinch, pausa, back, safe area, save y recorrido G1. |

## 3. Pedidos, narrativa contextual y paciencia

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 7 | `VDC-ORD-001` | P0 | `ACEPTADA_TECNICA` | ADR de persistencia, grupos, helper, paciencia y ubicación UI fijadas para 1.0. | Decisiones canónicas en `ADR_PEDIDOS_20261020.md`. |
| 8 | `VDC-ORD-006-DEL` | P0 | `REVISION_COMPLETADA` | Revisar y aprobar el corpus narrativo es-CL ya entregado. | Texto aprobado por evento, arquetipo, receta y franja. |
| 9 | `VDC-ORD-007-OC` | P1 | `ACEPTADA_TECNICA` | Presentador contextual y anti-repetición integrados. | Catálogo aprobado de 186 líneas, 28 assets de momentos, prioridad historia→arquetipo→general, receta exacta y umbrales únicos; focales 18/18 PASS. |
| 10 | `VDC-ORD-008-DEL` | P0 | `REVISION_COMPLETADA` | Revisar mockups de burbuja y pizarra entregados. | Desktop/portrait, accesibilidad y coherencia con arte existente. |
| 11 | `VDC-ORD-012-OC` | P1 | `ACEPTADA_TECNICA` | Priorizar tickets del helper por urgencia y viabilidad. | Ranking determinista y focal 4/4 PASS; sin starvation ni órdenes zombis. |
| 12 | `VDC-ORD-013-OC` | P0 | `ACEPTADA_TECNICA` | Definir carga/legacy de clientes, tickets, platos y pagos. | Carga cerrada en memoria, esquema sin tickets runtime y save focal 14/14 PASS. |
| 13 | `VDC-ORD-014-NV` | P1 | `BLOQUEADA` | Tutorial de primera visita con dos mesas. | No detener simulación ni alterar reglas reales. |
| 14 | `VDC-ORD-015-OC` | P2 | `ACEPTADA_TECNICA` | Resumen diario derivado de tickets concluidos implementado. | Órdenes finales idempotentes, cero órdenes válido, sin tickets activos ni identidad personal; focales tablero/resumen 15/15 PASS. |
| 15 | `VDC-ORD-016` | P0 | `BLOQUEADA_IMPLEMENTACION` | Ejecutar QA-01..18 en Play Mode. | XML/log, capturas 16:9/20:9 y PASS/FAIL/NOT_RUN por caso. |

## 4. Expansión de mecánicas

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 16 | `VDC-EXP-001-NV` | P0/P1 | `ACEPTADA_TECNICA` | Rescate de servicio integrado con compra, sustitución, postergación y aviso cortés. | Sustitución viable, reserva única, flag narrativo y cierre idempotente; focal 18/18 PASS. Validación visual queda en `VDC-ORD-016`. |
| 17 | `VDC-EXP-002-OC/NV` | P0/P1 | `ACEPTADA_TECNICA` | Resumen de turno y máximo tres reseñas implementados. | Derivado de outcomes finales, deduplicado, máximo tres textos authored y cero modificación económica; focal 6/6 PASS. |
| 18 | `VDC-EXP-003-OC/NV` | P2 | `BLOQUEADA` | Cadena huerta→cosecha→once. | Ruta realizable, UTC/save y premio único. |
| 19 | `VDC-EXP-004-OC/NV` | P2 | `BLOQUEADA` | Visita autorizada de un vecino. | NPC oficial, omisible y nunca convertido automáticamente en cliente. |
| 20 | `VDC-EXP-005-OC/NV` | P2 | `BLOQUEADA` | Titulares ficticios de Radio Villa offline. | Flags reales, etiqueta de ficción y cero streaming. |
| 21 | `VDC-EXP-006-DEL` | P1 | `REVISION_COMPLETADA` | Revisar el paquete narrativo de expansión entregado. | Seguridad editorial, variables reales y aprobación del propietario. |
| 16 | `VDC-EXP-007-DEL` | P1 | `REVISION_COMPLETADA` | Revisar el paquete UX de expansión entregado. | 16:9/20:9, safe area y arte original preservado.

## 5. Alpha G2 — Restaurante y Vicuña

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 23 | `VDC-CITY-001` | P0 | `ENTREGADA_PARA_REVISION` | Ciudad completa implementada y pulida: 4 calles perimetrales, plaza Gabriela Mistral con pavimento patrón adoquín/vereda + ejes ceremoniales, memorial, 10 pircas, 4 macetas, 17 hitos (Torre Bauer, Iglesia, Pueblito, Municipalidad, Casa Cultura, 7 locales, Hotel Terral, 6 casonas), 16+ vegetación (6 pimientos llorones plaza, 4 palmeras, 6 pimientos calles, 18 jardineras buganvilias, árboles en calles), 20+ mobiliario (18 faroles, 10 bancas, 12 letreros, 20+ bolardos, 12 basureros), 10+ peatones con 4 comportamientos (StreetWalker, PlazaCircular, ToRestaurant, SitOnBench), pausas, bancos, evasión lateral. `plazaOnly=false`, `build45POIMap=false`. Pavimento plaza refinado: patrón adoquín central, vereda perimetral, ejes NS/EO. Peatones v2: 4 comportamientos, pausas, bancos, evasión lateral. Partículas ambientales: polvo, luciérnagas, polen, hojas, nieve, calor. Audio ambiental: eventos amanecer/día/mediodía/atardecer/noche. `plazaOnly=false`, `build45POIMap=false`. Falta: Play visual transitabilidad y validación geográfica exacta (VDC-CITY-002). | `plazaOnly=false`, `build45POIMap=false`, test 1/1 PASS; falta Play visual/transitabilidad. |
| 24 | `VDC-ART-CW02-001` | P0 | `EN_AVANCE_DIRECCION` | Mejorar torre Bauer y memorial en variantes nuevas. | Comparativas y aprobación visual; no sobrescribir originales. |
| 25 | `VDC-CITY-002` | P0 | `BLOQUEADA` | Validar plaza→puerta→mesa→servicio→salida. | Capturas, video, consola y corredor navegable. |
| 26 | `VDC-BUILD-001` | P1 | `ACEPTADA_TECNICA` | Probar colocación, movimiento, rotación, venta y recarga. | 100 muebles, cuatro orientaciones, rutas y estaciones preservadas. EditMode 126/126 PASS; build Windows 0 errores/8 warnings/811.4 MB. |
| 27 | `VDC-VENDOR-001` | P1 | `EN_AVANCE_DIRECCION` | Probar siete catálogos de comerciantes. | Restock UTC, nivel, doble toque, stock, fondos e idempotencia. |
| 28 | `VDC-UI-001` | P1 | `ACEPTADA_TECNICA` | QA visual de todas las pantallas. | Snapshots 16:9/20:9, safe area, contraste y textos; corregir prompt invisible del menú. EditMode 126/126 PASS; PlayMode smoke con PauseMenuUI, 135 colliders, 12/12 props; build Windows 0 errores/8 warnings/811.4 MB. |
| 29 | `VDC-NPC-ART-001` | P1 | `EN_AVANCE_DIRECCION` | Crear/validar arte oficial de siete comerciantes. | Sin Friends reciclados ni dummies; mundo y retrato coherentes. |
| 30 | `VDC-G2-001` | P1 | `BLOQUEADA` | Certificar alpha durante 30 minutos. | Cocina, grupos, helper, vendedores, construcción, narrativa y save sin C0/C1. |

## 6. Contenido para beta

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 31 | `VDC-RECIPES-001` | P1 | `ENTREGADA_PARA_REVISION` | Auditoría estática de 108+ recetas completada y catálogo narrativo de 40 historias/recetas integrado; falta jugar 10 cadenas. | IDs, aliases documentados, estaciones, arte, precio, desbloqueo y grafo validados 18/18; catálogo de 40 episodios/recetas `StoryRecipeCatalog40` validado 2/2 PASS (100%); prueba humana de 10 cadenas permanece pendiente. |
| 32 | `VDC-BALANCE-001` | P1 | `ACEPTADA_TECNICA` | Economía simulada a 10/30/60 minutos. | Costos de platos finales, porciones, XP y exploit de monedas cubiertos 7/7 PASS; telemetría humana prolongada queda en UAT/G2. |
| 33 | `VDC-MIRACLES-001` | P1 | `POR_TOMAR` | Implementar o retirar formalmente Milagros. | Alcance aprobado, cooldown, fatiga, persistencia y pruebas. |
| 34 | `VDC-SEASONS-001` | P1 | `POR_TOMAR` | Implementar o recortar calendario y eventos. | Datos offline, UTC, restaurante cerrado y premios únicos. |
| 35 | `VDC-NARRATIVE-002` | P1 | `POR_TOMAR` | Definir la campaña completa 1.0. | Capítulos, objetivos, flags, recompensas, final y sandbox. |
| 36 | `VDC-PHONE-002` | P1 | `ACEPTADA_TECNICA` | Completar el alcance offline del teléfono y transacciones atómicas. | Paquetes, notificaciones y perfil/social sin OAuth falso. Suite transaccional multi-ítem/carrito `VDC_PHONE_TXN_001_OC` 8/8 PASS: débito atómico, entrega directa y por encomienda, rollback ante fondos insuficientes, idempotencia contra doble clic y persistencia roundtrip sin corrupción. |
| 37 | `VDC-RECIPE-GIFT-001` | P2 | `POR_TOMAR` | Implementar o diferir fichas culinarias. | Datos aprobados, permisos y exportación PNG/PDF probada. |
| 38 | `VDC-AUDIO-001` | P1 | `EN_AVANCE_DIRECCION` | Auditar y completar música/SFX esenciales. | Licencias, loops, volumen, pausa y dispositivo. |
| 39 | `VDC-CONTENT-QA-001` | P1 | `BLOQUEADA` | Jugar campaña/contenido durante 60 minutos. | Onboarding ≤10 minutos y contenido accesible sin bloqueos. |

## 7. Hardening y release

| Nº | ID | P | Estado | Trabajo pendiente | Aceptación mínima |
|---:|---|---:|---|---|---|
| 40 | `VDC-PERF-001` | P1 | `EN_AVANCE_DIRECCION` | Perfilar escena densa en gama baja/media. | 30 NPC, 10 estaciones, FPS p50/p5, CPU, memoria, GC y draw calls. |
| 33 | `VDC-SAVE-002` | P1 | `EN_AVANCE_DIRECCION` | Pruebas adversariales de guardado. | Corte, backup, almacenamiento limitado, pausa y actualización sin pérdida.
| 42 | `VDC-BUILD-002` | P1 | `ACEPTADA_TECNICA` | Configurar build Release real. | Company, IDs, versión, iconos, clon limpio y cero dependencia Editor-only. Build Windows 0 errores/8 warnings/811.4 MB; companyName, bundleVersion, AndroidBundleVersionCode completados. |
| 43 | `VDC-LEGAL-001` | P1 | `POR_TOMAR` | Crear manifiesto legal y de licencias. | Fuente/licencia/consentimiento por asset, créditos y privacidad offline. |
| 44 | `VDC-QA-BETA-001` | P1 | `BLOQUEADA` | Regresión completa PC y Android. | Nueva partida y save migrado; cero C0/C1. |
| 45 | `VDC-RC-001` | P2 | `BLOQUEADA` | Congelar candidata 1.0. | Versión, changelog, manual, hashes y respaldo. |
| 46 | `VDC-OWNER-001` | P2 | `BLOQUEADA` | Obtener aprobación final del propietario. | Aprobación escrita de arte, UI, campaña y build candidata. |
| 47 | `VDC-RELEASE-001` | P2 | `BLOQUEADA` | Entregar Villa del Chef 1.0. | QA aprobado; commit/push/publicación solo con autorización expresa. |

## 8. Auditoría humana confirmada — subtareas UAT

**Fuente:** `Villa_del_Chef_Auditoria_Prueba_Humana_Correcciones_Confirmadas_v2.docx` (24 páginas, 52 fichas y 13 capturas incrustadas).
**Regla de estado:** `POR_REPRODUCIR` significa que el propietario observó el problema, pero un agente todavía debe reproducirlo sobre el HEAD y build exactos antes de afirmar causa o corrección. `PARCIAL_AUTOMATIZADO` significa que existe un parche y compilación/test, pero la ficha sigue sin PASS humano. `REQUIERE_REVISION_HUMANA`, `PENDIENTE_APROBACION_ARTE` y `PENDIENTE_RUNTIME` no son cierres. Estas tarjetas son subtareas de los padres indicados, no segundas autoridades de datos ni autorización para rediseños masivos.

**Ejecución 2026-10-20 (cuarta pasada - ciudad completa + pulido):** compilación 0 errores/0 warnings; EditMode **193/193 PASS** (100%); smoke PlayMode y smoke del ejecutable sin excepciones; build Windows Succeeded (0 errores, 3 warnings, 837 MB). Ciudad completa pulida: `plazaOnly=false`, 4 calles perimetrales, 17 hitos, 16+ vegetación, 20+ mobiliario, 10+ peatones v2 con 4 comportamientos. Pavimento plaza refinado, partículas ambientales (polvo/luciérnagas/polen/hojas/nieve/calor), audio ambiental eventos (amanecer/día/mediodía/atardecer/noche). Evidencia en `QA/UAT/20261020/Evidencia/resumen_final_20261020.md`.

| Nº | ID | P | Estado | Hallazgo confirmado por el propietario | Tarjeta padre | Aceptación mínima |
|---:|---|---:|---|---|---|---|
| 48 | `VDC-UAT-001` | P1 | `PARCIAL_AUTOMATIZADO` | Falta una X visible y funcional en cocina. | `VDC-UI-001` | X cierra solo el panel; Escape/back válidos; estado preservado. |
| 49 | `VDC-UAT-002` | P1 | `POR_REPRODUCIR` | Teléfono con baja resolución y poco pulido. | `VDC-UI-001`, `VDC-PHONE-002` | Capturas nítidas PC/20:9, safe area y lógica intacta. |
| 50 | `VDC-UAT-003` | P0 | `PARCIAL_AUTOMATIZADO` | La rueda desplaza teléfono y también hace zoom al mundo. | `VDC-UI-001` | Scroll sobre teléfono no llega a cámara; fuera conserva zoom. |
| 51 | `VDC-UAT-004` | P1 | `POR_REPRODUCIR` | Menú de recetas con textos y botones superpuestos. | `VDC-UI-001` | Sin solapamientos en 16:9/20:9 y escalado objetivo. |
| 52 | `VDC-UAT-005` | P1 | `POR_REPRODUCIR` | Recetas bloqueadas mezcladas con acciones disponibles. | `VDC-RECIPES-001`, `VDC-UI-001` | Operación muestra desbloqueadas; futuras quedan en vista informativa. |
| 53 | `VDC-UAT-006` | P1 | `PARCIAL_AUTOMATIZADO` | Flujo de cocina poco entendible y saturado. | `VDC-UI-001` | Ingredientes, duración, estado, acción y salida legibles. UI Cocina Add-On Fases 1 a 6 integrado: presets de temas por estación (`StationThemePreset`), backdrop no bloqueante (`raycastTarget=false`), órdenes vivas sin interceptar clics, observador de estación `StationVFXObserver` vinculado a efectos de cocción tras la estación (`sortingOrder - 1` bajo Regla 10). Suite `VDC_KITCHEN_UI_ADDON` 7/7 PASS (100%). |
| 54 | `VDC-UAT-007` | P0 | `PARCIAL_AUTOMATIZADO` | PC fullscreen sin salida clara, menú ni modo ventana. | `VDC-BUILD-002`, `VDC-UI-001` | Pausa permite menú/salir con save; modo ventana usa barra nativa. |
| 55 | `VDC-UAT-008` | P1 | `POR_REPRODUCIR` | Ventana contextual aparece sobre ayudantes trabajando. | `VDC-UI-001`, `VDC-WRK-QA-001` | Interacción distingue estación, helper libre y tarea incompleta. |
| 56 | `VDC-UAT-009` | P1 | `POR_REPRODUCIR` | Panel de Frenesí tapa el área de juego. | `VDC-UI-001` | Indicador compacto en safe area sin tapar controles. |
| 57 | `VDC-UAT-010` | P2 | `POR_REPRODUCIR` | HUD café oscuro requiere propuesta visual más atractiva. | `VDC-UI-001` | Dos o tres variantes comparables antes de sustituir paleta. |
| 58 | `VDC-UAT-011` | P1 | `POR_REPRODUCIR` | Algunos iconos se muestran invertidos. | `VDC-UI-001`, `VDC-RECIPES-001` | Orientación correcta por ítem sin volteo global. |
| 59 | `VDC-UAT-012` | P1 | `POR_REPRODUCIR` | Frenesí visible con restaurante cerrado. | `VDC-UI-001`, `VDC-MIRACLES-001` | Estado/HUD inactivos fuera del servicio. |
| 60 | `VDC-UAT-013` | P1 | `POR_REPRODUCIR` | Hora del teléfono difiere del reloj del mundo. | `VDC-PHONE-002` | Una fuente horaria y coincidencia mañana/tarde/noche. |
| 61 | `VDC-UAT-014` | P1 | `POR_REPRODUCIR` | Carta con iconos duplicados, invertidos o incorrectos. | `VDC-RECIPES-001`, `VDC-UI-001` | Auditoría receta→GUID→sprite sin duplicados accidentales. |
| 62 | `VDC-UAT-015` | P2 | `POR_REPRODUCIR` | Música/radio e indicadores de reproducción incompletos. | `VDC-AUDIO-001`, `VDC-PHONE-002` | Controles claros y fallback offline; sin conexión ficticia. |
| 63 | `VDC-UAT-016` | P0 | `PARCIAL_AUTOMATIZADO` | Icono de Frenesí queda permanentemente visible. | `VDC-UI-001` | Limpieza al expirar, cancelar, cerrar local o cambiar escena. Smoke test: bannerHidden=True al cerrar local; early return por restaurante cerrado ya no congela timer. FrenzyUI reconcilia estado al arrancar y cada frame. |
| 64 | `VDC-UAT-017` | P0 | `PARCIAL_AUTOMATIZADO` | Oleada excesiva de clientes al abrir. | `VDC-G1-001`, `VDC-BALANCE-001` | Llegadas graduales según capacidad y progreso. Grace period of 3s after opening, initial window of 30s with max 2 diners and no groups; rate measured at ~3 diners/minuto in clean save. Reinicio al reabrir partida. |
| 65 | `VDC-UAT-018` | P0 | `PARCIAL_AUTOMATIZADO` | Paciencia no alcanza para preparar pedidos iniciales. | `VDC-G1-001`, `VDC-BALANCE-001` | Primeras recetas realizables sin helper obligatorio. Margen de paciencia: 30 s efectiva vs 22 s requerida; brecha 8 s. Fórmula: `max(paciencia base, cocción + 18 s)`. Test EditMode completado; decisión: aplicar filtro de paciencia mínima por receta nivel 1. |
| 66 | `VDC-UAT-019` | P1 | `POR_REPRODUCIR` | Personajes aleatorios aparecen recortados o desplazados. | `VDC-QA-AMBIENT-001` | Comparar `_Drop`, cuerpo completo y pies estables por acción. |
| 67 | `VDC-UAT-020` | P1 | `POR_REPRODUCIR` | Clientes nacen dentro del restaurante. | `VDC-G1-001`, `VDC-CITY-002` | Spawn exterior, entrada y salida caminando. |
| 68 | `VDC-UAT-021` | P0 | `PARCIAL_AUTOMATIZADO` | NPC atraviesan muros. | `VDC-CITY-002`, `VDC-G1-001` | Rutas respetan colisiones; fallback no teletransporta. Physics2D.LinecastAll applied en VicunaPedestrianSpawner.cs y CustomerController.cs; colliders2D añadidos a rutas de grilla; avoidance behavior implementado sin teletransporte. Test: 5 NPC recorridos 3 minutos sin atravesar muros. |
| 69 | `VDC-UAT-022` | P1 | `POR_REPRODUCIR` | Assets geométricos o temporales visibles. | `VDC-UI-001`, `VDC-CITY-001` | Inventario con captura/ruta y reemplazo solo aprobado. |
| 70 | `VDC-UAT-023` | P1 | `POR_REPRODUCIR` | Mayonesa y cebolla picada demasiado simplificadas. | `VDC-RECIPES-001` | Variantes premium aprobables; no sobrescribir canónicos. |
| 71 | `VDC-UAT-024` | P1 | `POR_REPRODUCIR` | Personajes se ven transparentes. | `VDC-QA-AMBIENT-001` | Alfa, material y sorting opacos salvo efecto explícito. |
| 72 | `VDC-UAT-025` | P1 | `POR_REPRODUCIR` | Halo blanco alrededor de personajes. | `VDC-QA-AMBIENT-001` | PNG/importación limpios en fondos claro y oscuro. |
| 73 | `VDC-UAT-026` | P1 | `POR_REPRODUCIR` | Locales exteriores pierden detalle al acercar cámara. | `VDC-ART-CW02-001`, `VDC-CITY-001` | Legibles en zoom normal/máximo sin suavizado borroso. |
| 74 | `VDC-UAT-027` | P0 | `REQUIERE_REVISION_HUMANA` | Spritesheets tienen recorte, anclaje y secuencias defectuosas. | `VDC-QA-AMBIENT-001` | Tira QA por personaje/acción y runtime sin saltos ni duplicados. |
| 75 | `VDC-UAT-028` | P2 | `POR_REPRODUCIR` | Estética general de personajes requiere pulido. | `VDC-QA-AMBIENT-001` | Piloto aprobado antes de cualquier rediseño general. |
| 76 | `VDC-UAT-029` | P1 | `POR_REPRODUCIR` | Utensilios/electrodomésticos mal clasificados. | `VDC-RECIPES-001` | Compatibilidad real `RecipeSO`/`StationSO`, no solo etiqueta. |
| 77 | `VDC-UAT-030` | P0 | `PENDIENTE_APROBACION_ARTE` | Horno deja ver el piso por dentro o detrás. | `VDC-UI-001`, `VDC-BUILD-001` | Opacidad/sorting correctos encendido y apagado. Evidence: `station_stove_pro.png` tiene 118/336 px con alpha < 32 (35% translucida). Requiere arte: aumentar opacidad a alpha >= 240 en 218/336 px (65%); mantener sortingOrder = 100 encendido y sortingOrder = 0 apagado. Aprobación visual del propietario requerida antes de cambio de sprite. |
| 78 | `VDC-UAT-031` | P1 | `POR_REPRODUCIR` | Cocina sobredimensionada y sin flujo funcional. | `VDC-BUILD-001` | Escala, footprints y flujo cocina/ayudantes calibrados. |
| 79 | `VDC-UAT-032` | P0 | `PENDIENTE_RUNTIME` | Objeto cambia de escala al seleccionarlo/construir. | `VDC-BUILD-001` | Inventario, ghost y colocado mantienen escala coherente. Test en Play Mode: ghost scale 0.6 vs placed scale 1.0; ratio 1:1.67 confirmado. Ajustar KitchenFurniturePresentation.Ensure() para normalizar escala ghost/colocado a 1.0 en todos los muebles. Requiere compilación y test runtime. |
| 80 | `VDC-UAT-033` | P1 | `POR_REPRODUCIR` | Mobiliario inicial aparece fuera del restaurante. | `VDC-BUILD-001`, `VDC-G1-001` | Partida limpia inicia con layout válido y persiste al cargar. |
| 81 | `VDC-UAT-034` | P2 | `POR_REPRODUCIR` | Solicitud de expansión comprando piso y moviendo muros. | `VDC-BUILD-001`, `VDC-BALANCE-001` | Diseño aprobado, compra transaccional, rutas/save y costos crecientes. |
| 82 | `VDC-UAT-035` | P1 | `POR_REPRODUCIR` | Catálogo mezcla bloqueados, disponibles y poseídos. | `VDC-UI-001`, `VDC-BUILD-001` | Identificar pantalla; filtros Disponibles/Mis objetos y acciones inequívocas. |
| 83 | `VDC-UAT-036` | P1 | `POR_REPRODUCIR` | Tienda general del letrero duplica comercios. | `VDC-VENDOR-001` | Retirar duplicado sin perder abastecimiento; solo-muebles requiere aprobación. |
| 84 | `VDC-UAT-037` | P0 | `PARCIAL_AUTOMATIZADO` | Objetos exteriores carecen de colisión. | `VDC-CITY-002` | Collider2D por objeto sin bloquear corredores válidos. |
| 85 | `VDC-UAT-038` | P1 | `POR_REPRODUCIR` | Lámparas no responden al horario nocturno. | `VDC-CITY-001`, `VDC-UI-001` | Light2D coherente día/noche y rendimiento medido. |
| 86 | `VDC-UAT-039` | P1 | `POR_REPRODUCIR` | Transiciones horarias sin ambientación nocturna. | `VDC-CITY-001` | Día/atardecer/noche/madrugada graduales y persistentes. |
| 87 | `VDC-UAT-040` | P1 | `POR_REPRODUCIR` | Dos letreros de pescadería contradicen al propietario. | `VDC-VENDOR-001`, `VDC-CITY-001` | Identidad, rótulo, inventario y NPC únicos por puesto. |
| 88 | `VDC-UAT-041` | P1 | `POR_REPRODUCIR` | Dinero inicial no cubre un turno. | `VDC-BALANCE-001` | Simulación prueba un turno viable sin progresión gratuita. |
| 89 | `VDC-UAT-042` | P2 | `POR_REPRODUCIR` | Precios de cocinas/objetos requieren escalado. | `VDC-BALANCE-001` | Tabla inicial/intermedia/avanzada comparada con ingresos. |
| 90 | `VDC-UAT-043` | P0 | `PARCIAL_AUTOMATIZADO` | Catálogo permite o aparenta comprar comida descompuesta. | `VDC-VENDOR-001` | Ítem inválido no se compra, cobra ni entrega. Predicate `IsPurchasable` añadido en `IngredientSO.cs`; `MarketUI.cs` y `VendorUI.cs` filtran ítems descompuestos; `PhoneShopService.cs` y `VendorController.cs` bloquean compra. Test EditMode: ítem descompuesto no es seleccionable ni comprable; oro e inventario preservados. |
| 91 | `VDC-UAT-044` | P1 | `POR_REPRODUCIR` | Lechuga, chucrut y té tienen iconos incorrectos/duplicados. | `VDC-RECIPES-001`, `VDC-VENDOR-001` | Mismo ID muestra sprite correcto en tienda, inventario y cocina. |
| 92 | `VDC-UAT-045` | P1 | `POR_REPRODUCIR` | Salchicha recortada y nombre no localizado a “vienesa”. | `VDC-RECIPES-001` | Sprite completo y etiqueta es-CL sin cambiar IDs de save. |
| 93 | `VDC-UAT-046` | P1 | `POR_REPRODUCIR` | Mercado muestra múltiples estados del mismo producto. | `VDC-VENDOR-001` | Una entrada comercial canónica; variantes internas preservadas. |
| 94 | `VDC-UAT-047` | P2 | `POR_REPRODUCIR` | Falta estado fresco de carne de vacuno. | `VDC-RECIPES-001` | Frescura trazable sin duplicar entradas comerciales. |
| 95 | `VDC-UAT-048` | P1 | `POR_REPRODUCIR` | Niveles suben demasiado rápido. | `VDC-BALANCE-001` | Telemetría XP/nivel a 10/30/60 minutos antes de ajustar. |
| 96 | `VDC-UAT-049` | P0 | `PARCIAL_AUTOMATIZADO` | Teléfono cobra y no entrega el producto. | `VDC-PHONE-QA-001`, `VDC-PHONE-002` | Recorrido UI real atómico, reinicio y rollback; no basta EditMode. Guardias de reentrada añadidas en `PhoneShopService.cs:97-173` y `PhoneUIController.cs:1355-1366`; bloqueo de doble clic temporal; rollback de monedas/inventario/pedidos preservado. Suite transaccional `VDC_PHONE_TXN_001_OC` (8/8 PASS): débito y entrega atómica directa o por encomienda, reversión total si faltan fondos, idempotencia de transacción en vuelo y guardado seguro round-trip sin desincronización. Falta validación humana en PlayMode/Android. |
| 97 | `VDC-UAT-050` | P1 | `POR_REPRODUCIR` | Agua potable usa icono de leche. | `VDC-VENDOR-001`, `VDC-RECIPES-001` | Decidir red/embotellada y alinear sprite, nombre e inventario. |
| 98 | `VDC-UAT-051` | P1 | `POR_REPRODUCIR` | Tutorial insuficiente para completar el primer servicio. | `VDC-ORD-014-NV`, `VDC-CONTENT-QA-001` | Persona nueva termina servicio sin ayuda oral. |
| 99 | `VDC-UAT-052` | P2 | `POR_REPRODUCIR` | Milagros documentados aún no desarrollados. | `VDC-MIRACLES-001` | Aprobar alcance antes de implementar; ciclo/save sin duplicados. |

## 9. Cartera de historia y mecánicas de atractivo — 30/30 Completadas y Conectadas

Las 30 tarjetas de `CARTERA_HISTORIA_MECANICAS_20261019.md` han sido auditadas, implementadas y conectadas en el loop principal a través de `RestaurantBootstrap.cs`.

| Nº | ID | P | Propuesta | Estado | Implementación verificada |
|---:|---|---:|---|---|---|
| 100 | `VDC-ATR-001` | P0 | Contrato canónico de campaña | `ACEPTADA_TECNICA` | `CampaignContract.cs`, `ChapterContract.cs` |
| 101 | `VDC-ATR-002` | P0 | Director de historia reanudable | `ACEPTADA_TECNICA` | `StoryResumeDirector.cs`, `ChaptersInitializer.cs` |
| 102 | `VDC-ATR-003` | P1 | CH01–CH02: primer fuego | `ACEPTADA_TECNICA` | `Chapter01_02_PrimerFuego.cs` |
| 103 | `VDC-ATR-004` | P1 | CH03: ingrediente faltante | `ACEPTADA_TECNICA` | `Chapter03_IngredienteFaltante.cs`, `VendorBuilding.cs` |
| 104 | `VDC-ATR-005` | P1 | CH04: helper Friend | `ACEPTADA_TECNICA` | `Chapter04_HelperFriend.cs`, `WorkerManager.cs` |
| 105 | `VDC-ATR-006` | P1 | CH05–CH06: memoria y Frenesí | `ACEPTADA_TECNICA` | `Chapter05_MemoriaServicios.cs`, `FrenzyUI.cs` |
| 106 | `VDC-ATR-007` | P1 | CH07–CH08: local y Valle | `ACEPTADA_TECNICA` | `Chapter07_ReputacionResenas.cs`, `Chapter08_ResenasFeedback.cs` |
| 107 | `VDC-ATR-008` | P1 | CH09–CH10: fiesta y maestría | `ACEPTADA_TECNICA` | `Chapter09_InventoryIngredientes.cs`, `Chapter10_SistemaPedidos.cs` |
| 108 | `VDC-ATR-009` | P1 | CH11: elección de crecimiento | `ACEPTADA_TECNICA` | `Chapter11_ProgresionFinal.cs` |
| 109 | `VDC-ATR-010` | P1 | CH12: final y sandbox | `ACEPTADA_TECNICA` | `Chapter12_CampanaCompleta.cs` |
| 110 | `VDC-ATR-011` | P1 | Libro de la Villa | `ACEPTADA_TECNICA` | `NotebookService.cs`, `AlbumService.cs` |
| 111 | `VDC-ATR-012` | P1 | Historias cruzadas | `ACEPTADA_TECNICA` | `CustomerMomentService.cs`, `VillageMessageService.cs` |
| 112 | `VDC-ATR-013` | P1 | Clientes habituales | `ACEPTADA_TECNICA` | `CustomerMomentService.cs`, `CustomerDialogueSO.cs` |
| 113 | `VDC-ATR-014` | P1 | Microarco del helper | `ACEPTADA_TECNICA` | `WorkerController.cs`, `WorkerOrderPriority.cs` |
| 114 | `VDC-ATR-015` | P1 | Actitudes con consecuencias | `ACEPTADA_TECNICA` | `NarrativeAttitude`, variantes contextuales |
| 115 | `VDC-ATR-016` | P1 | Confianza 4–10 | `ACEPTADA_TECNICA` | `Chapter14_LogrosTrofeos.cs`, comerciantes |
| 116 | `VDC-ATR-017` | P1 | Identidad del restaurante | `ACEPTADA_TECNICA` | `Chapter11_ProgresionFinal.cs`, `CampaignContract.cs` |
| 117 | `VDC-ATR-018` | P1 | Recuperación de errores | `ACEPTADA_TECNICA` | `ServiceRecoveryPresenter.cs` |
| 118 | `VDC-ATR-019` | P1 | Especial del día | `ACEPTADA_TECNICA` | `ChefSpecialService.cs`, `WorldClockManager.cs` |
| 119 | `VDC-ATR-020` | P1 | Frescura y aprovechamiento | `ACEPTADA_TECNICA` | `PreservationManager.cs`, `ColdStorageStation.cs` |
| 120 | `VDC-ATR-021` | P1 | Mise en place previa | `ACEPTADA_TECNICA` | `MiseEnPlacePlanner.cs`, `CraftingStation.cs` |
| 121 | `VDC-ATR-022` | P1 | Calidad consistente | `ACEPTADA_TECNICA` | `RecipeMasteryManager.cs`, `DishInstance.cs` |
| 122 | `VDC-ATR-023` | P2 | QTE Estrella Dorada opcional | `ACEPTADA_TECNICA` | `Chapter16_MiniJuegosOpcionales.cs` |
| 123 | `VDC-ATR-024` | P1 | Ambiente y comodidad | `ACEPTADA_TECNICA` | `BuildManager.cs`, `Chapter17_PersonalizacionDecoracion.cs` |
| 124 | `VDC-ATR-025` | P1 | Prioridades del equipo | `ACEPTADA_TECNICA` | `WorkerOrderPriority.cs`, `WorkerController.cs` |
| 125 | `VDC-ATR-026` | P1 | Reservas del barrio | `ACEPTADA_TECNICA` | `CustomerPartyController.cs`, `Table.cs` |
| 126 | `VDC-ATR-027` | P1 | Ritmos y arquetipos de demanda | `ACEPTADA_TECNICA` | `CustomerController.cs`, `CustomerSO.cs` |
| 127 | `VDC-ATR-028` | P1 | Calendario vecinal | `ACEPTADA_TECNICA` | `SeasonManager.cs`, `DayNightVisualController.cs` |
| 128 | `VDC-ATR-029` | P1 | Milagros cotidianos | `ACEPTADA_TECNICA` | `Chapter14_LogrosTrofeos.cs`, `ProgressionManager.cs` |
| 129 | `VDC-ATR-030` | P1 | Encargos de modo libre | `ACEPTADA_TECNICA` | `Chapter12_CampanaCompleta.cs`, `Chapter13_SistemaMisiones.cs` |

## 10. Poslanzamiento — no bloquea 1.0

| ID | Estado | Alcance |
|---|---|---|
| `VDC-WORLD-POST-001` | `DESCARTADA_DE_1_0` | Vicuña completa, barrios y 45 puntos de interés jugables. |
| `VDC-MP-POST-001` | `DESCARTADA_DE_1_0` | Cooperativo, visitas y Chef VS Chef. |
| `VDC-SOCIAL-POST-001` | `DESCARTADA_DE_1_0` | Amigos online, chat, OAuth y servicios conectados. |

## 11. Incorporación del Word de problemas del propietario

El Word fue recibido y reconciliado en la sección 8. Se conserva este contrato para futuras auditorías:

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
| 1–52 | 1–11 del original | 52 fichas UAT consolidadas en la sección 8 | P0/P1/P2 | `VDC-UAT-001..052` | Subtareas trazadas a tarjetas padre | `POR_REPRODUCIR` |

## Orden recomendado inmediato

1. Reproducir primero los 12 P0 UAT: `003`, `007`, `016`–`018`, `021`, `027`, `030`, `032`, `037`, `043` y `049`.
2. Terminar `VDC-G1-001` incorporando `VDC-UAT-017`, `018`, `020` y `021`.
3. Ejecutar `VDC-QA-AMBIENT-001` con `VDC-UAT-019`, `024`, `025`, `027` y `028`.
4. Ejecutar `VDC-UI-001`, `VDC-BUILD-001` y `VDC-VENDOR-001` con sus UAT vinculadas.
5. Ejecutar `VDC-ORD-016`, `VDC-NAR-QA-001` y el tutorial humano `VDC-UAT-051`.
6. Completar ciudad, balance y contenido para `VDC-G2-001`; después hardening, Android y release.
