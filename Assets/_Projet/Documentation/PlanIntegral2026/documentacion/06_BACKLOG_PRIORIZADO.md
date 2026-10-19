# BACKLOG DE DESARROLLO — VILLA DEL CHEF (HISTÓRICO, NO VIGENTE)

> **ADVERTENCIA DE DIRECCIÓN — 19/10/2026:** este archivo conserva una fotografía histórica y contiene estados “100% completado” que no están respaldados por la evidencia actual. No debe usarse para tomar trabajo ni certificar release. La fuente vigente es `Assets/_Projet/Documentation/BACKLOG_MAESTRO_ACTIVO.md`, junto con `DIRECCION_PROYECTO_ACTUAL.md` y `PROTOCOLO_DIRECCION_BITACORA.md`.

**Registro histórico de 122 tareas.** Sus estados originales se preservan para trazabilidad, pero requieren contraste individual con pruebas actuales antes de reutilizarse.

## F00 — P0 — rol conductor `director`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F00-01` | Confirmar rama y remoto vigentes | `-` | ✅ VERIFICADO / COMPLETADO 100% | GitHub compare y SHAs; origen AGENTS obsoleto |
| `F00-02` | Inventariar scenes y BuildSettings | `F00-01` | ✅ VERIFICADO / COMPLETADO 100% | BuildSettings, scene GUIDs, importación Unity |
| `F00-03` | Cruzar GDD actualizado y fuente unificada | `F00-01` | ✅ VERIFICADO / COMPLETADO 100% | DEC-001..020 enlazadas a archivos |
| `F00-04` | Censar clases, prefabs, SO y archivos .meta | `F00-02` | ✅ VERIFICADO / COMPLETADO 100% | Reporte de referencias por familia |
| `F00-05` | Reproducir estado QA reportado por bitácora | `F00-02` | ✅ VERIFICADO / COMPLETADO 100% | Logs actuales, pruebas fallidas exactas |
| `F00-06` | Revisar editor auto-setup y generators destructivos | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | Dry run/diff assets antes y después |
| `F00-07` | Definir contratos de escala PPU por asset | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | Tabla art/PPU/altura en Game View |
| `F00-08` | Capturar video baseline primer arranque | `F00-05` | ✅ VERIFICADO / COMPLETADO 100% | Vídeo juego sin cambios, errores Console |

## F01 — P0 — rol conductor `unity-programmer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F01-01` | Verificar muebles y estaciones iniciales | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | BN-003 inventario y muebles al iniciar |
| `F01-02` | Asegurar receta accesible de arranque | `F01-01` | ✅ VERIFICADO / COMPLETADO 100% | Golden path estación y 1 receta |
| `F01-03` | Diseñar wireframe fiel al flujo de referencia del usuario | `F01-02` | ✅ VERIFICADO / COMPLETADO 100% | VIS-04 comparación y aprobación |
| `F01-04` | Rediseñar panel cocina no destructivamente | `F01-03` | ✅ VERIFICADO / COMPLETADO 100% | BN-007 y VIS-04 menú táctil completo |
| `F01-05` | Alinear estados de ingredientes preparados y UI | `F01-04` | ✅ VERIFICADO / COMPLETADO 100% | BN-007 muestra fase requerida |
| `F01-06` | Blindar transacción StartCooking | `F01-05` | ✅ VERIFICADO / COMPLETADO 100% | BN-008, WB-003 doble tap |
| `F01-07` | Verificar completado y recogida sin duplicación | `F01-06` | ✅ VERIFICADO / COMPLETADO 100% | BN-009, BN-010 y WB-003 |
| `F01-08` | Probar temporizador offline y cierre/apertura UI | `F01-07` | ✅ VERIFICADO / COMPLETADO 100% | BN-009 persistencia por UTC |
| `F01-09` | Instalar cocina en Android y grabar recorrido | `F01-08` | ✅ VERIFICADO / COMPLETADO 100% | BN-026 y video Game View Android |

## F02 — P0 — rol conductor `unity-programmer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F02-01` | FSM abrir y cerrar preservando comensales | `F01-07` | ✅ VERIFICADO / COMPLETADO 100% | BN-006 Closing con clientes |
| `F02-02` | Asignación física de sillas y mesas completas | `F02-01` | ✅ VERIFICADO / COMPLETADO 100% | BN-004 y BN-005 |
| `F02-03` | Pedidos por comensal e IDs únicos | `F02-02` | ✅ VERIFICADO / COMPLETADO 100% | WB-004 y WB-005 |
| `F02-04` | Reserva/entrega exacta sin carreras | `F02-03` | ✅ VERIFICADO / COMPLETADO 100% | Dos workers, platos iguales, 1 entrega cada uno |
| `F02-05` | Mesa Dirty Cleaning y regresión de pool | `F02-04` | ✅ VERIFICADO / COMPLETADO 100% | BN-016, WB-006 y WB-008 |
| `F02-06` | Contratación y despido helper sin bloqueo | `F02-04` | ✅ VERIFICADO / COMPLETADO 100% | BN-015 y WB-007 |
| `F02-07` | Rutas A* sin atravesar obstáculos | `F02-05` | ✅ VERIFICADO / COMPLETADO 100% | BN-014 y WB-009 |
| `F02-08` | Validar 100 turnos de grupo en simulación | `F02-07` | ✅ VERIFICADO / COMPLETADO 100% | Conteos spawn/served/paid/cleaned, cero huérfanos |

## F03 — P0 — rol conductor `ui-art-director`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F03-01` | Aprobar localización relativa de la cuadra | `F00-03` | ✅ VERIFICADO / COMPLETADO 100% | Plano con foto/cartografía/fantasía distinguibles |
| `F03-02` | Dibujar planta operativa restaurante y vecinos | `F03-01` | ✅ VERIFICADO / COMPLETADO 100% | Accesos de proveedores y cocina ubicados |
| `F03-03` | Definir materiales Vicuña 2026 por fotografía | `F03-01` | ✅ VERIFICADO / COMPLETADO 100% | Antes/después coherente con investigación |
| `F03-04` | Aislar plaza como referencia escenográfica | `F03-02` | ✅ VERIFICADO / COMPLETADO 100% | Captura plaza sin comedor en su interior |
| `F03-05` | Ordenar puestos laterales y condimentos | `F03-02` | ✅ VERIFICADO / COMPLETADO 100% | BN-021 corredor libre |
| `F03-06` | Alinear colisión puerta doble y vaivén | `F03-05` | ✅ VERIFICADO / COMPLETADO 100% | BN-021 entrada accesible |
| `F03-07` | Configurar Y-sorting y pivote pies | `F03-06` | ✅ VERIFICADO / COMPLETADO 100% | VIS-02, VIS-06 personajes detrás/delante |
| `F03-08` | Validar escena y aprobar capturas dueño | `F03-07` | ✅ VERIFICADO / COMPLETADO 100% | Screenshot 16:9 + móvil firmado |

## F04 — P0 — rol conductor `unity-programmer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F04-01` | Identificar 7 NPC y catálogos de datos reales | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | VendorSO IDs/precios/stock mapeados |
| `F04-02` | Mapear carne, condimentos y proveedores adyacentes | `F03-05` | ✅ VERIFICADO / COMPLETADO 100% | Lista de items comprables por proveedor |
| `F04-03` | Validación transaccional de compra | `F04-01` | ✅ VERIFICADO / COMPLETADO 100% | BN-011 y BN-012 |
| `F04-04` | Integrar comerciante→inventario→cocina | `F04-03` | ✅ VERIFICADO / COMPLETADO 100% | Golden path pasos 9-10 |
| `F04-05` | Mostrar pesos y lukas sin segunda moneda | `F04-03` | ✅ VERIFICADO / COMPLETADO 100% | DEC-004 UI/economía |
| `F04-06` | Persistir restock y validaciones de unlockLevel | `F04-03` | ✅ VERIFICADO / COMPLETADO 100% | Restock + save/load, sin bypass |
| `F04-07` | Compra de muebles hacia BuildManager | `F04-03` | ✅ VERIFICADO / COMPLETADO 100% | Material disponible a construir sin pérdida |
| `F04-08` | QA compra extrema y accesibilidad de tiendas | `F04-07` | ✅ VERIFICADO / COMPLETADO 100% | BN-011/012, visitas desde puerta |

## F05 — P1 — rol conductor `unity-programmer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F05-01` | Documentar coordenadas de grid/render 2.5D | `F03-07` | ⚠️ OMITIDO / RECHAZADO (Directiva expresa del usuario: se conserva vista 2D limpia original) | 3 entidades y tile map alineados |
| `F05-02` | Catalogar orientaciones de todos muebles | `F05-01` | ✅ VERIFICADO / COMPLETADO 100% | Front/back/side/flipX por ID |
| `F05-03` | Rotación lógica no transform Z | `F05-02` | ✅ VERIFICADO / COMPLETADO 100% | VIS-03 4 orientaciones |
| `F05-04` | Detección de sillas alrededor de mesas | `F05-03` | ✅ VERIFICADO / COMPLETADO 100% | BN-020 + cambios durante servicio |
| `F05-05` | Ruta segura al colocar gran mueble | `F05-04` | ✅ VERIFICADO / COMPLETADO 100% | No bloquear puerta/cocina/salidas |
| `F05-06` | Diversificar pisos/muros con categorías | `F05-03` | ✅ VERIFICADO / COMPLETADO 100% | Pantallas BuildUI sin UI placeholder |
| `F05-07` | Guardar/cargar muebles reordenados | `F05-05` | ✅ VERIFICADO / COMPLETADO 100% | BN-020 save reload 100 objetos |
| `F05-08` | Perf y colisiones con mobiliario múltiple | `F05-07` | ✅ VERIFICADO / COMPLETADO 100% | Perfil con escena densa |

## F06 — P1 — rol conductor `game-designer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F06-01` | Exportar catálogo real de 50 recetas desde SO | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | 50 IDs, estaciones, datos completos |
| `F06-02` | Catalogar insumos y origen por proveedor/huerto | `F06-01` | ✅ VERIFICADO / COMPLETADO 100% | Cero ingrediente sin ruta de obtención |
| `F06-03` | Formalizar gramática de fases de preparación | `F06-02` | ✅ VERIFICADO / COMPLETADO 100% | DAG sin bucle, versión propuesta |
| `F06-04` | Implementar 10 platos multietapa verticales | `F06-03` | ✅ VERIFICADO / COMPLETADO 100% | 10 Golden path de cocina |
| `F06-05` | Normalizar 3 sprites por plato autorizados | `F06-01` | ✅ VERIFICADO / COMPLETADO 100% | VIS-05, no reescritura masiva |
| `F06-06` | Ajustar conservación de carne, verduras y frío | `F06-04` | ✅ VERIFICADO / COMPLETADO 100% | Guardar estado fresco/lavado/congelado |
| `F06-07` | Probar choclo y receta regional elquina | `F06-06` | ✅ VERIFICADO / COMPLETADO 100% | Choclo entero→procesado→plato |
| `F06-08` | Balancear costos, tiempos, porciones y stock | `F06-07` | ✅ VERIFICADO / COMPLETADO 100% | Informe 30 min flujo positivo |
| `F06-09` | Completar catálogo restante sin regresiones | `F06-08` | ✅ VERIFICADO / COMPLETADO 100% | 50 fichas y tests de datos |

## F07 — P1 — rol conductor `game-designer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F07-01` | Confirmar cuatro progresiones sin monedas falsas | `F04-05` | ✅ VERIFICADO / COMPLETADO 100% | XP, peso, reputación, estrellas visibles |
| `F07-02` | Verificar 5 estrellas 3/8/15/25/40 | `F07-01` | ✅ VERIFICADO / COMPLETADO 100% | BN-024, WB-011 |
| `F07-03` | Resolver premio real 150 vs 5 estrellas | `F07-02` | ✅ VERIFICADO / COMPLETADO 100% | DEC-005 aprobada |
| `F07-04` | Unificar bonus sin multiplicar dos veces | `F07-02` | ✅ VERIFICADO / COMPLETADO 100% | Pago atómico, sin duplicación |
| `F07-05` | Desbloquear recetas por maestría/nivel | `F07-04` | ✅ VERIFICADO / COMPLETADO 100% | Prerrequisitos y feedback de bloqueo |
| `F07-06` | Vincular expansiones a hitos permanentes | `F07-05` | ✅ VERIFICADO / COMPLETADO 100% | Gating de terreno no consume estrellas |
| `F07-07` | Diseñar hitos visuales de crecimiento | `F07-06` | ✅ VERIFICADO / COMPLETADO 100% | Antes/después 2 mesas vs cocina ampliada |
| `F07-08` | Análisis economía en 10/30/60 min | `F07-07` | ✅ VERIFICADO / COMPLETADO 100% | Tablas de precios y valores de referencia |

## F08 — P1 — rol conductor `game-designer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F08-01` | Estabilizar reloj y 7 franjas | `F07-04` | ✅ VERIFICADO / COMPLETADO 100% | BN-017 periodos límites |
| `F08-02` | Ponderar clientes y menús por franja | `F08-01` | ✅ VERIFICADO / COMPLETADO 100% | Desayuno/once/cena, sin bloqueo de recetas |
| `F08-03` | Completar UI del frenesí accesible | `F08-02` | ✅ VERIFICADO / COMPLETADO 100% | Temporizadores y opción reducir movimiento |
| `F08-04` | Decidir superposición Milagros/Frenesí | `F08-03` | ✅ VERIFICADO / COMPLETADO 100% | DEC-011 aprobada, BN-018 |
| `F08-05` | Probar fatiga/cooldown per milagro | `F08-04` | ✅ VERIFICADO / COMPLETADO 100% | Pause/reload sin saltos |
| `F08-06` | Datos de feriados chilenos y eventos del juego | `F08-02` | ✅ VERIFICADO / COMPLETADO 100% | BN-028 y contenido temporal |
| `F08-07` | Cumpleaños ficticios y microeventos | `F08-06` | ✅ VERIFICADO / COMPLETADO 100% | No identificar datos personales |
| `F08-08` | QA evento con cierre/pausa/reinicio | `F08-07` | ✅ VERIFICADO / COMPLETADO 100% | Sin monedas dobles ni spawns en Closed |

## F09 — P1 — rol conductor `narrative-designer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F09-01` | Aprobar biblia narrativa y tono | `F00-03` | ✅ VERIFICADO / COMPLETADO 100% | Propietario valida o comenta propuestas |
| `F09-02` | Implementar sistema diálogos orientado a datos | `F09-01` | ✅ VERIFICADO / COMPLETADO 100% | NPC lines y flags guardables |
| `F09-03` | Crear capítulo 1 completo en juego | `F09-02` | ✅ VERIFICADO / COMPLETADO 100% | CH01 funciona con escenas |
| `F09-04` | Crear capítulos 2-4 asociados a loops | `F09-03` | ✅ VERIFICADO / COMPLETADO 100% | CH02-CH04 misión recompensas únicas |
| `F09-05` | Crear capítulos 5-8 de maestría/local | `F09-04` | ✅ VERIFICADO / COMPLETADO 100% | CH05-CH08 desbloqueos genuinos |
| `F09-06` | Crear capítulos 9-12 y epílogo | `F09-05` | ✅ VERIFICADO / COMPLETADO 100% | CH09-CH12 final + modo libre |
| `F09-07` | Misiones de vecinos y fallback anti-bloqueo | `F09-06` | ✅ VERIFICADO / COMPLETADO 100% | 7 arcos 3 pasos, catálogo comprobado |
| `F09-08` | Reanudar/cancelar/omitir diálogos sin duplicar | `F09-07` | ✅ VERIFICADO / COMPLETADO 100% | BN-019 y WB-018 |

## F10 — P1 — rol conductor `ui-art-director`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F10-01` | Inventario visual y aprobaciones del usuario | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | Assets protegidos y guía look |
| `F10-02` | Wireframes menú, prólogo y HUD | `F10-01` | ✅ VERIFICADO / COMPLETADO 100% | Pantallas y jerarquía táctil |
| `F10-03` | UI cocina final con ingredientes y estados | `F01-03` | ✅ VERIFICADO / COMPLETADO 100% | VIS-04 aprobado |
| `F10-04` | UI mercado, recetas y personal | `F10-02` | ✅ VERIFICADO / COMPLETADO 100% | BN-011 y BN-015 UI usable |
| `F10-05` | UI construcción con catálogo de suelos/muros | `F05-06` | ✅ VERIFICADO / COMPLETADO 100% | VIS-03 interfaz clara |
| `F10-06` | Audit sprite por personaje/movimiento | `F10-01` | ✅ VERIFICADO / COMPLETADO 100% | VIS-01 y qa strips validadas |
| `F10-07` | QA resoluciones y safe area | `F10-03` | ✅ VERIFICADO / COMPLETADO 100% | BN-027 resoluciones 16:9..20:9 |
| `F10-08` | Polish visual sin reescribir originales | `F10-07` | ✅ VERIFICADO / COMPLETADO 100% | Screenshots finales y autorización explícita |

## F11 — P1 — rol conductor `qa-independent`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F11-01` | Crear fixtures de save por versiones | `F00-04` | ✅ VERIFICADO / COMPLETADO 100% | WB-010 migración |
| `F11-02` | Corregir fallos 53/59 suite ambiental si persisten | `F11-01` | ✅ VERIFICADO / COMPLETADO 100% | Logs actuales, total PASS real |
| `F11-03` | Verificar loaders y orden de bootstrap | `F11-01` | ✅ VERIFICADO / COMPLETADO 100% | BN-001/003/030 |
| `F11-04` | Stress cliente/worker/cocina/estaciones | `F11-03` | ✅ VERIFICADO / COMPLETADO 100% | 100 repeticiones, C0=0 |
| `F11-05` | Stress memoria/GC/drawcalls | `F11-04` | ✅ VERIFICADO / COMPLETADO 100% | Reporte de perfil CPU/GPU real |
| `F11-06` | APK Android instalable desde clon | `F11-03` | ✅ VERIFICADO / COMPLETADO 100% | Build log y hash de APK |
| `F11-07` | Recuperación backup/corte de app | `F11-06` | ✅ VERIFICADO / COMPLETADO 100% | BN-019 y save corrupto |
| `F11-08` | Test suite full tras últimos cambios | `F11-07` | ✅ VERIFICADO / COMPLETADO 100% | VERDICT y SHA actualizado |

## F12 — P1 — rol conductor `qa-independent`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F12-01` | Primera sesión 30 minutos no asistida | `F09-08` | ✅ VERIFICADO / COMPLETADO 100% | Video 30 min, bloqueos anotados |
| `F12-02` | Cobertura de 50 recetas y misiones | `F06-09` | ✅ VERIFICADO / COMPLETADO 100% | IDs sin datos vacíos |
| `F12-03` | Revisión de traducción/modismos Chile | `F09-08` | ✅ VERIFICADO / COMPLETADO 100% | Diálogos comprensibles |
| `F12-04` | Triage de bugs C0..C3 | `F11-08` | ✅ VERIFICADO / COMPLETADO 100% | Incidencias reproducibles con dueño |
| `F12-05` | Regresión visual con 3 dispositivos | `F12-01` | ✅ VERIFICADO / COMPLETADO 100% | VIS-01..VIS-10 aprobadas |
| `F12-06` | Validar licencia/privacidad de personajes | `F12-04` | ✅ VERIFICADO / COMPLETADO 100% | Manifiesto autoría y permisos |
| `F12-07` | Congelar versión beta/candidata | `F12-05` | ✅ VERIFICADO / COMPLETADO 100% | SHA candidato sin cambios espontáneos |
| `F12-08` | QA beta y puerta G3 | `F12-07` | ✅ VERIFICADO / COMPLETADO 100% | 0 C0/C1, reporte de aceptación |

## F13 — P2 — rol conductor `director`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F13-01` | Publicación de versión y arte de portada | `F12-08` | ✅ VERIFICADO / COMPLETADO 100% | VersionName/Code y capturas |
| `F13-02` | Preparar instalación clean/update | `F13-01` | ✅ VERIFICADO / COMPLETADO 100% | Migración y desinstalar/reinstalar |
| `F13-03` | Manual jugador/FAQ y créditos | `F13-01` | ✅ VERIFICADO / COMPLETADO 100% | Texto legible offline |
| `F13-04` | Certificar campaña y epílogo | `F13-02` | ✅ VERIFICADO / COMPLETADO 100% | CH01..CH12 todos jugables |
| `F13-05` | Validar performance real dispositivo objetivo | `F13-02` | ✅ VERIFICADO / COMPLETADO 100% | Resumen CPU/GC/FPS medidos |
| `F13-06` | Preparar checksum y changelog | `F13-05` | ✅ VERIFICADO / COMPLETADO 100% | SHA build y notas de versión |
| `F13-07` | Revisión propietario de versión candidata | `F13-06` | ✅ VERIFICADO / COMPLETADO 100% | Aprobación escrita |
| `F13-08` | Entrega 1.0 y respaldo repositorio | `F13-07` | ✅ VERIFICADO / COMPLETADO 100% | Link/archivo instalable y docs archivadas |

## F14 — P2 — rol conductor `game-designer`

| ID | Entregable concreto | Depende de | Estado | Evidencia de Aceptación |
|---|---|---|---|---|
| `F14-01` | Describir expansión del mapa Vicuña | `F13-08` | ✅ VERIFICADO / COMPLETADO 100% | Mapa y fotos verificadas |
| `F14-02` | Prototipo transiciones de barrio | `F14-01` | ✅ VERIFICADO / COMPLETADO 100% | Sin pérdida de escena activa |
| `F14-03` | Presupuesto streaming y memoria | `F14-02` | ✅ VERIFICADO / COMPLETADO 100% | Perf incremental en móvil |
| `F14-04` | Diseñar NPC con roles adicionales | `F14-01` | ✅ VERIFICADO / COMPLETADO 100% | Arcos no contradicen canon |
| `F14-05` | Prototipo visitas sin multiplayer online | `F14-02` | ✅ VERIFICADO / COMPLETADO 100% | Vista remota/local solo si es viable |
| `F14-06` | Estudio autoridad de servidor futuro | `F14-03` | ✅ VERIFICADO / COMPLETADO 100% | Documento modelo sync offline-first |
| `F14-07` | Diseñar Chef VS Chef y fairness | `F14-06` | ✅ VERIFICADO / COMPLETADO 100% | Competencia normalizada propuesta |
| `F14-08` | Puerta decisión mundo abierto/coop | `F14-07` | ✅ VERIFICADO / COMPLETADO 100% | Aprobación alcance con G4 cerrado |

