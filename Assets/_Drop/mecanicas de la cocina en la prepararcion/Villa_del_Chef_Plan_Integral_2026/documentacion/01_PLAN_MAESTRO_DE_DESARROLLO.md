# VILLA DEL CHEF — PLAN MAESTRO DE DESARROLLO HASTA RELEASE
Versión de propuesta 1.0 — 16/10/2026. Complemento a los GDD originales, no los sustituye. Repositorio baseline: `feature/gravitas-full-integration@de255cf0`; comparar con `main@499c87b` antes de cada intervención.

## 1. Visión de producto y límites
Videojuego cozy de simulación y gestión gastronómica para móvil, con versión PC de pruebas, en pixel art isométrico 2.5D, situado en un entorno inspirado en Vicuña contemporánea. El jugador elige nombre y protagonista, abre un restaurante modesto, domina comida chilena, atiende grupos, cultiva, compra ingredientes a vecinos, construye y configura el espacio, mejora reputación, descubre la vida del barrio y expande progresivamente su proyecto. La historia y la identidad de Vicuña enriquecen el servicio, no lo sustituyen.

**Pilares invariantes:** `identidad del personaje`, `cocinar`, `atender`, `administrar`, `crear local propio`, `progresar`, `descubrir Vicuña`. Los primeros seis son demostrables en una cuadra; el séptimo crece después. Sin barra de energía, sin gemas ni tickets. Pesos y lukas como presentación económica. Diálogos chilenos naturales. El protagonista queda fijo por partida; helper reemplazable. El restaurante cierra nuevas entradas sin expulsar clientes existentes.

**Fuente de verdad:** instrucción reciente aprobada > investigación unificada 16/10 > documentos de diseño > AGENTS si no contradice lo anterior > código observado > bitácoras históricas. Todo desacuerdo que cambia experiencia del propietario abre ADR/DEC, nunca se resuelve silenciosamente.

## 2. Qué se entiende por «juego terminado»
No equivale a tener 100% del texto y 100% de las clases compilando. Proponemos niveles de lanzamiento:
- **G0 — Compilación reproducible**: desde un clon limpio, escenas y ScriptableObjects resuelven referencias; tests mínimos verdes; advertencias conocidas catalogadas.
- **G1 — Vertical Slice jugable**: el flujo desde el prólogo hasta el cierre, guardado y carga del primer servicio pasa sin pasos manuales de Editor.
- **G2 — Alpha de restaurante**: cocina completa aprobada visualmente; mesas, rutas, comerciantes, empleados, construcción y progreso no pierden estado bajo interacción normal.
- **G3 — Beta de la cuadra**: narrativa de barrio, recetas, eventos, opciones, experiencia de 30–60 minutos, rendimiento Android y regresión aprobados.
- **G4 — Release single-player 1.0**: primera campaña cerrada con final de arco, bucles repetibles, guardados migrables, QA de dispositivos, accesibilidad básica, créditos y licencia de assets.
- **G5 — Expansión futura**: ciudad/mundo más amplio, social, cooperativo, Chef VS Chef; explícitamente no bloquea G4.

**Regla de cierre:** evidencia de ejecución DESPUÉS del último cambio. Ninguna tarea cuenta DONE solo porque una bitácora dice «100%».

## 3. Dependencias principales
`Auditoría de repositorio -> Contrato visual isométrico -> Vertical Slice de cocina -> Clientes y servicio -> Comercio de la cuadra -> Persistencia y transacciones -> Balance y progresión -> Narrativa y eventos -> QA móvil -> Lanzamiento`. En paralelo: historia, datos de recetas, política de arte y documentación. Multijugador solo tras estabilidad del single-player.

## 4. Fases con salidas medibles

### F00 — Congelar baseline y recuperar control (P0)
**Razón:** distintas ramas, Word y AGENTS difieren; sin baseline la IA puede deshacer trabajo.
**Trabajo:** identificar remoto/branch; inventariar Assets/_Projet y guías; sacar SHA y estado de escenas, prefabs, SO y meta GUID; extraer reportes anteriores; documentar todas las discrepancias. Prohibir generadores de arte masivos. Resolver con propietario las decisiones DEC-001 a DEC-009 que afectan trabajo inmediato.
**Entregables:** `AUDITORIA_BASELINE.md`, matriz requisito→código→prueba→captura, ADR activos, reporte de estado «archivo encontrado / prueba ejecutada / pendiente». Capturar rendimiento y logs de baseline sin alterar escenas.
**Pruebas:** clon limpio/importación; build Editor; validación de GUIDs, `.meta`, escena Boot; checks automáticos referenciados a SHA. **Gate:** sin errores de importación estructurales, riesgos críticos clasificados.

### F01 — Vertical Slice de cocina inicial (P0)
**Trabajo:** habilitar cocina inicial utilizable sin editor manual. Verificar 1 horno, 1 fogón/parrilla, estación de preparación, fregadero donde corresponda, estantería, mostrador, mesas y sillas; recetas desbloqueadas realmente compatibles con estaciones; inventario inicial no explotable. Establecer flujo `comprar/tener ingrediente -> preparar -> procesar -> cocinar -> recoger -> colocar en mostrador -> entregar -> cobrar` y animación contextual del protagonista. UI inspirada en la claridad operacional de las capturas compartidas, pero no copiada: pestañas de estación, tarjetas con imagen auténtica, ingredientes propios, contador disponible/requerido, fases e íconos grandes, tiempo, cola visual, CTA contextual.
**Pruebas:** usar ingredientes suficientes/insuficientes; tap repetido; estación ocupada; cerrar panel; timer offline; recoger dos veces; mostrador lleno; mover estación cocinando; reentrar desde guardado; pausas; teclado/ratón y Android táctil. **Gate:** 10 servicios completos consecutivos sin softlock ni pérdida de ingredientes; capturas aprobadas por propietario.

### F02 — Clientes, grupos, personal y restaurante (P0)
**Trabajo:** validar `Closed -> Opening -> Open -> Closing -> Closed` como máquina de estados; al cerrar, bloquear spawns sin abandonar comensales. Exigir una mesa por grupo, asientos únicos, pedido por persona, entrega por identidad exacta, pago único, suciedad, limpieza por ayudante o jugador; rutas peatonales/camino accesible a mostrador y salida. Elenco Friends dinámico sin duplicación y con outfits correctos. Integrar tutorial de contratar/retirar helper sin carreras.
**Pruebas:** 1,2,3,4 clientes; mesa de 2 con 1 persona ocupa completa; pedido repetido en mesas distintas; cliente sale en medio de espera; worker despedido con plato reservado; sin sitio para entrar; cerrar con 4 grupos; pool reutilizado 100 veces. **Gate:** 100 ciclos cliente/grupo automatizados + video de 10 ciclos manuales sin deuda de estados.

### F03 — Una cuadra auténtica en Vicuña de 2026 (P0)
**Trabajo:** elegir ubicación relativa frente a Plaza Gabriela Mistral usando cartografía y referencias ya reunidas; fijar un mapa de la cuadra con restaurante central y puestos laterales, entrada/salida, cruces, veredas, calzadas y colisiones. No poblar la plaza de mesas jugables ni trasladar edificio al siglo XIX. Plaza como referencia externa/cenital y futuro mapa. Asfalto, adoquín, solera, rampa y fachada se resuelven con evidencia de cada tramo. Establecer puertas de vaivén y variaciones de muros/suelos sin tapar flujos.
**Pruebas:** navega protagonista y 4 NPC sin atravesar portales ni estancarse; no hay proveedor bloqueado, no se superpone un puesto; Y-sort bajo mobiliario; cambios de cámara no deforman proporciones. **Gate:** plano de una cuadra + captura Game View + aprobación visual.

### F04 — Comerciantes, inventario y economía (P0)
**Trabajo:** integrar siete NPC existentes, con foco actual en Bruno/carne, condimentos, Elena/Tomás y sus catálogos reales; inventario, precios CLP, restock, bloqueo por nivel, tooltips, operación transaccional. Distinguir compras de ingrediente, maquinaria, semillas, craft y recetas. La compra es una transacción indivisible y guardable: validación saldo+stock+destino, descuento, entrega, persistencia, notificación.
**Pruebas:** stock 0, moneda insuficiente, repetición de tap, inventario lleno, gestor nulo, fallo guardado, rollback, volver al restaurante. **Gate:** ciclo faltante→comprar→cocinar probado en móvil y sin saldos negativos.

### F05 — Edición de restaurante, física y perspectiva (P1)
**Trabajo:** UI de construcción por categorías, múltiples suelos, paredes y orientaciones. Grid lógico separado de vista 2.5D. Mobiliario sin rotación física de sprite boca abajo: variantes frente/espalda/lateral y flip correcto. Mesas 1x1/2x2/banquete con silla vinculable, footprints y colisiones. Mover muebles sin borrar proceso ni bloquear rutas; autocorrección visual reversible. Expansión física de cocina y comedor antes de nuevo barrio.
**Pruebas:** rotación 4 direcciones, perspectiva y sombras, colisiones, undo/cancel, guardar/cargar 100 muebles, vender/colocar mientras se prepara comida. **Gate:** no objetos flotantes, pies cortados, muebles de cabeza, caminos bloqueados ni pérdida de guardado.

### F06 — Gastronomía profunda, 50 recetas y conservación (P1)
**Trabajo:** consolidar catálogo de 50 recetas chilenas y regionales desde GDD, cada una con ID estable, ingredientes originales, variantes, receta de mise en place, estación, tiempos, costo, 3 representaciones visuales, porciones, precio y desbloqueos. Preparación de verduras, cortes de carne, lavado, frío, microondas/horno/fritura/olla, compost cuando corresponda. Validar ciclo del choclo y platos elquinos; evitar ingredientes mágicos que cambian sin pasos.
**Pruebas:** validación de grafo sin receta inaccesible, ningún ingrediente sin origen, balance de flujos negativos, timers offline, estaciones incorrectas, recetas desbloqueadas según menú del día. **Gate:** 50 fichas de datos auditadas y no solo enumeradas; al menos 10 flujos multietapa completos probados antes del lote restante.

### F07 — Economía de progreso y maestría (P1)
**Trabajo:** compatibilizar nivel general, estrellas por receta (servicios pagados), reputación y desbloqueos, sin monedas premium. Mantener balance inicial (dos mesas) y cambios visibles al remodelar. Documentar bonus cada estrella, prerrequisitos de receta, recompensas, precios, coste de ingredientes y retornos marginales. Separar 5★ a 40 servicios y reto especial a 150 (DEC-005 pendiente de aprobación).
**Pruebas:** 39→40, 149→150, pago duplicado, refund, cambios de nivel, migración de save, no saltarse prerrequisitos. **Gate:** tabla de economía con curvas a 10/30/60 minutos y cero exploit identificado.

### F08 — Tiempo, Frenesí, Milagros, horarios, fiestas (P1)
**Trabajo:** siete franjas desde WorldClock, ponderación de desayuno/almuerzo/once/cena y libertad de cocinar fuera de horario. Frenesí como efecto global de intervalo/racha, con UX no intrusiva; Milagros por personaje/hito con cooldown y fatiga cortos y sin energía. Eventos 18 de septiembre, Halloween, Navidad, Año Nuevo, cumpleaños y microeventos, programados sin requerir internet. Estado temporal persistente y predecible.
**Pruebas:** franja límite, reloj en pausa, carga offline, cambio de fecha UTC, superposición Frenesí/Milagro, duplicación de bonus, evento con restaurante cerrado, contador negativo. **Gate:** matriz estado-tiempo y 30 escenarios automáticos.

### F09 — Campaña argumental, NPCs y diálogos (P1)
**Trabajo:** construir la narrativa original propuesta en `02_BIBLIA_NARRATIVA_Y_MISIONES.md`, con capítulo, objetivos de juego, conflicto cotidiano, decisión significativa, diálogo natural, recompensa, bandera de guardado, condiciones y continuidad. Personajes de ficción se diferencian de identidades Friends, no inventar biografías reales. Modo libre tras misiones y capítulos optativos entre servicios; cada personaje tiene 3 estados de relación, hábitos, comida y música preferida solo si el propietario aprueba.
**Pruebas:** saltar cinemática, misión repetida, cierre de restaurante durante diálogo, ayudas contextuales y saves en mitad de conversación. **Gate:** capítulo 1 completo en Play Mode con narrativa, cocina y elección integrada; arco principal con final y sandbox posterior.

### F10 — Identidad gráfica definitiva y UX móvil (P1)
**Trabajo:** estandarizar pantallas de inicio, prólogo, HUD, cocina, mercado, personal, construcción, misiones, recetas y opciones con sistema visual propio. Asegurar accesibilidad básica y tamaños táctiles; contraste, safe-area, escalado 16:9/20:9, teclado y Android. Para arte: fiel al personaje base, cocina/aparatos con volumen, comida con claridad tipo `Completo Italiano`, elementos botánicos detallados. Nunca redibujar assets sin requerimiento y revisión individual.
**Pruebas:** snapshot de 12 pantallas × 5 resoluciones, selección de botones, textos largos, localización chilena, captions de estado, animación sin flashing molesto. **Gate:** comparativa antes/después y aprobación propietario.

### F11 — Integridad técnica, datos, soporte y performance (P1)
**Trabajo:** centralizar esquema de guardado versionado y migraciones, operaciones idempotentes y orden de carga. Detectar referencias faltantes, performance, GC spikes, colliders y bounds. Suite test de EDitor/Play Mode y creación de APK reproducible. Conservación, crafting y cocción offline usando marcas UTC cuando corresponde, no energía.
**Pruebas:** migración N→N+1 con copia, crash durante save, archivo truncado, respaldo, guardado tras 10 compras, pulso de app Android; perfil CPU/GPU/memoria, 30 NPC, 10 estaciones y 200 decoraciones. **Gate:** objetivos presupuestados por dispositivo y sin fallos bloqueantes abiertos.

### F12 — Beta integral, contenido y seguridad editorial (P1)
**Trabajo:** sesiones cerradas con usuarios, tabla de problemas y reproducibilidad, onboarding ≤10 min, menús comprensibles y satisfacción tras 30 min. Revisión licencias/atribuciones y nombres reales. Opciones de audio y guardado. Prueba horizontal (nueva partida hasta capítulo final) y vertical (stress de cada subsistema). Parches solo por prioridad documentada.
**Pruebas:** regresión tras cada fix, instalación limpia sin assets editor-only, dispositivo de gama media y básico, pruebas de no conectividad, batería, pausa y almacenamiento limitado. **Gate:** 0 severidad crítica/alta sin mitigación; aprobación contenido y arte.

### F13 — Release 1.0 single-player (P2)
**Trabajo:** versionar build, empaquetar APK/PC, iconos, pantalla inicial, versión, créditos, privacidad, changelog, copia de saves, manual jugador, copia de biblias y pruebas. Separar versiones candidatas y release; congelar contenido, corregir solo fallos.
**Pruebas:** instalar, actualizar desde beta, iniciar partida nueva y antigua, completar arco y guardar; tests de humo en cada plataforma objetivo. **Gate:** build instalado y experiencia completa confirmada; README claro.

### F14 — Poslanzamiento y mundo abierto (FUTURO, no bloquea 1.0)
**Trabajo:** estudio modular del centro de Vicuña; mapa cenital como base verificable, escenas por barrio/carga aditiva, visitas, talleres, comercio ampliado, cooperativo si demanda lo justifica, recetas intercambiables bajo licencia, competencias. Nunca ampliar la ciudad mientras cocina base sea inestable. **Gate inicial:** documento de visión, prototipo de streaming de escenas y presupuesto de dispositivos.

## 5. Sprint operativo recomendado — primeras seis iteraciones
| Sprint | Objetivo de jugador | Trabajo focal | Condición de cierre |
|---|---|---|---|
| S00 | Saber qué proyecto es «verdad» | Baseline, resolver bloqueos DEC, importar clon, reportar tests reales | Evidencias/versions consistentes |
| S01 | Preparar un plato con UI aceptable | Cocina, estaciones, receta, ingredientes, temporizador, panel | Vídeo de un plato entero |
| S02 | Servir/cobrar un grupo | Cliente/grupo, worker, dirty/cleaning, cierre normal | 10 ciclos sin softlock |
| S03 | Salir a comprar a vecinos | Cuadra frente plaza, Bruno, condimentos, vendedor, saldos | Compra y vuelta con guardado |
| S04 | Decorar sin romper servicio | Isometría, footprints, puertas, sillas, pasar a construcción y volver | Rutas y saves intactos |
| S05 | Completar primer capítulo | Diálogo, misiones, nivel/maestría, feedback y UI móvil | Primeros 30 min jugables y registrados |

## 6. Diseño de iteración técnica
Cada tarea pasa por `LEER -> REPRODUCIR -> ESPECIFICAR -> IMPLEMENTAR ACOTADO -> UNIT TEST -> PLAYMODE -> VISUAL -> ANDROID SI APLICA -> BITÁCORA -> REVISIÓN HUMANA -> COMMIT SI AUTORIZADO`. A los 2 fallos de enfoque, volver a investigación y solicitar diagnóstico alternativo; no entrar en bucle de reintentos idénticos. Si falla o falta Unity, informar qué NO fue posible ejecutar. Paralelizar lectura/artes/no dependientes; nunca cambios simultáneos a la misma escena, `.meta`, `AGENTS.md` o SaveData.

## 7. Matriz de responsabilidad
- **Director/coordinador:** alcance, conflicto de fuentes, orden y aprobación de un slice; no toca código sin contrato.
- **Ingeniería Unity:** modifica C#/prefabs/escenas autorizadas, agrega tests, preserva GUIDs, controla migraciones.
- **Arte y UX:** maqueta pantallas, revisa consistencia visual, enumera assets a conservar y cambios propuestos; no genera en lote.
- **Narrativa y diseño de contenidos:** historias, diálogos, misiones, recetas, progresión; marca como propuestas, nunca cambia scripts directamente.
- **QA independiente:** repite escenarios y busca casos adversarios; registra logs, GIF/PNG, build SHA y veredicto PASS/FAIL.
- **Archivista/bitácora:** actualiza evidencia y decisiones únicamente tras que cada área confirme cambios.
- **Propietario:** aprueba cambios de visión, sprites, interfaz, grandes migraciones y commits/push.

## 8. Definición de Done para cualquier tarjeta
ID, fuente exacta y requisito; branch/SHA; diseño o UX esperado; lista de archivos autorizada; tests automatizados realmente ejecutados después del último cambio; pasos de Play Mode; screenshot/video de visual si procede; Android si toca input/rendimiento; salvaguarda de datos/arte; cero regresiones nuevas; DEC resueltas; registro en bitácora; aprobación cuando corresponda.

## 9. Riesgos prioritarios
- **R1 — Declaración prematura de terminado:** muchas fases dicen completo en roadmap sin evidencia de Play Mode presente en esta revisión. Mitigar con veredicto por entorno.
- **R2 — Regeneración destructiva:** scripts de auto-setup pueden sobrescribir escenas, sprites, SO y valores finos. Mitigar con copia/branch, dry-run/diff y aprobación.
- **R3 — Contradicciones de documentos:** escala, moneda, arquitectura visual, maestría y Vicuña. Mitigar con DEC-001..020.
- **R4 — Softlock operativo:** pedidos, mesas, worker, mostrador y estaciones acoplados. Mitigar con tests de estados y transacciones.
- **R5 — Expansión de alcance:** ciudad abierta demasiado pronto; juego interminable. Mitigar con G4 single-player autocontenido.
- **R6 — Android distinto del Editor:** input, DPI, RAM, orientación, pausa y escritura de archivos. Mitigar con dispositivo temprano.
- **R7 — Assets sin licencia / privacidad de identidades:** confirmar permisos antes de distribución pública. Mitigar con manifiesto de autoría y consentimiento.

## 10. Entrega prioritaria de una sesión del agente
A) nombre exacto del sprint y requisito; B) tabla `antes/después`; C) cambios con file paths; D) tests con comando/log/SHA; E) capturas, video y pantalla comparada; F) riesgos y bugs pendientes; G) bitácora con fecha; H) siguiente tarea dependiente; I) no hacer commit hasta aprobación. La sesión NO se cierra diciendo «listo al 100%» salvo que el gate se haya ejecutado.
