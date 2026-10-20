# Tareas inmediatas para agentes

Fecha: 19 de octubre de 2026. La auditoría de integración ya fue aceptada. La prioridad vigente son bugs y QA del restaurante. Los agentes pueden leer y preparar evidencia en paralelo, pero ejecutan compilación/Unity por turnos según `PROTOCOLO_DIRECCION_BITACORA.md` §11.

> **DIRECCIÓN INTERINA (19/10/2026):** OpenCode toma la dirección hasta el regreso de Codex. NVIDIA: primero `VDC-NV-REG-001` (solo bitácora/evidencia, sin Unity) y después `VDC-BUG-CUST-001-VISUAL` (Unity, 3 Friends, 16:9/20:9, PASS/FAIL, liberar turno). OpenCode permanece sin Unity mientras NVIDIA lo use y avanza en el test de migración de save y la auditoría de recetas ya autorizada. Detalle: `AI_SESSION_LOG.md` → `VDC-DIR-INTERINA-01`.

> **Nueva épica P0 recibida desde `_Drop`:** pedidos narrativos, comandas y paciencia. El análisis y reparto oficial está en `ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md`. No cambia las tareas activas: NVIDIA termina `VDC-NV-REG-001` y la revisión visual; OpenCode termina `VDC-WRK-QA-001`. Después toman `VDC-ORD-004-NV` y `VDC-ORD-002-OC`, respectivamente. NVIDIA puede subdelegar ya los dossiers separados `VDC-ORD-006-DEL` y `VDC-ORD-008-DEL` bajo protocolo §12.

> **Expansión de mecánicas 2026:** sus 24 historias quedaron reconciliadas y distribuidas en `DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md`. No reemplaza la épica P0 anterior. NVIDIA puede subdelegar desde ahora `VDC-EXP-006-DEL` (narrativa) y `VDC-EXP-007-DEL` (UX), en carpetas documentales separadas y sin Unity/producto.

## Despacho actual para dos agentes

### NVIDIA — VDC-NV-REG-001 — Regularizar entrega declarada

**Estado:** POR TOMAR, antes de cualquier nueva modificación.  
**Modo:** documentar trabajo ya realizado; no rehacerlo ni editar producto.

Publicar en `ESTADO_NVIDIA.md` los IDs terminados, archivos exactos, baseline/HEAD, pasos ejecutados y rutas persistentes de logs/capturas. La carpeta local NVIDIA solo contiene actualmente `scene_view_baseline.png` del 18/10; si la evidencia final existe fuera del repositorio, copiarla bajo `Documentation/QA/PlazaRestaurante/NVIDIA/20261019/`. Después pasar a la tarjeta visual siguiente.

### NVIDIA, después de regularizar — VDC-BUG-CUST-001-VISUAL — QA del pedido sobre la cabeza

**Estado:** ACEPTADA por dirección el 19/10/2026; QA visual 16:9/20:9 con tres Friends y evidencia en `Documentation/QA/Customers/Codex/20261019/VisualBubble/`. No volver a tomar.
**Modo:** QA visual, sin modificar producto.

1. Registrar reserva por append; reservar solo una carpeta nueva de evidencia bajo `Assets/_Projet/Documentation/QA/Clientes/Agente1/20261019/`.
2. Leer `Documentation/QA/VDC-BUG-CUST-001_20261019.md` y revisar el diff de `CustomerController.cs` sin editarlo.
3. Reservar el turno Unity. Abrir `02_Restaurant` y probar al menos tres Friends de alturas/pivotes distintos, caminando y sentados.
4. Capturar Game View 16:9 y 20:9 mostrando: bocadillo sobre la cabeza, plato reconocible, nombre del cliente, nombre de receta y barra de paciencia.
5. Confirmar que el bocadillo no se refleja al caminar a izquierda/derecha y no baja al torso/pies al cambiar animación.
6. Entregar `PASS` o `FAIL` por criterio, capturas, resolución, consola y liberar el turno. Si falla, no corregir: indicar personaje, estado, coordenadas visuales y archivo probable.

**Prompt:**

> Toma `VDC-BUG-CUST-001-VISUAL`. Lee AGENTS, protocolo §11, reporte QA del bug y bitácora reciente. Reserva solo evidencia y el turno Unity. Sin editar producto, valida en `02_Restaurant` tres Friends caminando/sentados y captura 16:9 + 20:9 con bocadillo sobre cabeza, plato, nombre de cliente, receta y paciencia. Comprueba orientación izquierda/derecha. Publica PASS/FAIL por criterio, consola, tiempos y libera Unity. Sin commit/push.

### OpenCode — VDC-WRK-QA-001 — QA del ayudante real

**Estado:** ACEPTADA PLAY MODE por dirección el 19/10/2026; 6/6 casos PASS con Friend real y evidencia en `Documentation/QA/Workers/Codex/20261019/Runtime/`. No volver a tomar.
**Modo:** diagnóstico Play Mode, sin corregir durante la primera pasada.

1. Registrar reserva; escribir evidencia solo bajo `Assets/_Projet/Documentation/QA/Workers/Agente2/20261019/`.
2. Leer la guía `Documentation/QA/PlazaRestaurante/OpenCode/GUIA_QA_AYUDANTE_COCINA_AUTONOMA_20261019.md` y confirmar que el helper es un Friend contratado, nunca dummy/Tomas.
3. Preparar casos sin abrir Unity mientras Agente 1 tenga el turno: receta viable, ingredientes faltantes, estación ocupada, mostrador lleno, cancelación/despido y plato reservado.
4. Tras liberación de Agente 1, reservar Unity y ejecutar los casos en `02_Restaurant`; registrar transiciones, reservas liberadas, inventario antes/después y consola.
5. Entregar PASS/FAIL exacto y severidad. No modificar `WorkerProductionPlanner`, `WorkerController`, `WorkerManager`, cocina ni save sin una nueva tarjeta de corrección aprobada.

**Prompt:**

> Toma `VDC-WRK-QA-001`. Lee AGENTS, protocolo §11, backlog, bitácora reciente y la guía QA del ayudante. Reserva solo tu carpeta de evidencia. Prepara casos en paralelo, pero espera a que `VDC-BUG-CUST-001-VISUAL` libere Unity antes de reservar el turno. Prueba Friend contratado, receta viable, faltantes, estación ocupada, mostrador lleno, cancelación/despido y reservas. No corrijas en la primera pasada. Entrega PASS/FAIL, severidad, inventario/estado/consola, tiempos y libera Unity. Sin commit/push.

---

## Historial de despachos anteriores

## VDC-INT-QA-001 — Agente 1 — Auditoría e integración del lote actual

**Estado:** ACEPTADA — no volver a tomar. Evidencia entregada por OpenCode y repetida por dirección; suite vigente 22/22 PASS.  
**Rol recomendado:** IA de programación Unity o QA técnico.  
**Modo:** revisión y pruebas; no implementar funciones nuevas.

### Objetivo

Determinar si el lote local actual de narrativa, quests, diálogo, guardado y helper puede integrarse sin regresiones y convertir cualquier fallo en una tarea concreta.

### Antes de comenzar

1. Leer `AGENTS.md`, `COORDINACION_ACTUAL.md`, las últimas 180 líneas de `AI_SESSION_LOG.md` y `Character_Narrative_Vitacora.md`.
2. Registrar una entrada `VDC-INT-QA-001 | [AGENTE] | RESERVA` por append en `AI_SESSION_LOG.md`.
3. Reservar únicamente una carpeta nueva de evidencia bajo `Assets/_Projet/Documentation/QA/Integracion/Agente1/20261019/`. No editar todavía C#, assets, escenas ni documentos ajenos.

### Trabajo

1. Inventariar las 71 entradas actuales de `git status` y agruparlas por narrativa, quests/assets, helper y QA.
2. Confirmar que cada C# nuevo tiene `.meta`, que los 21 quests tienen pares `.asset/.meta` y que no hay archivos temporales o duplicados accidentales.
3. Revisar el diff de los 22 archivos modificados, buscando colisiones, APIs duplicadas, migraciones incompletas y cambios fuera del encargo registrado.
4. Ejecutar:
   - `dotnet build Assembly-CSharp.csproj --no-restore --nologo -v:q`
   - `dotnet build Assembly-CSharp-Editor.csproj --no-restore --nologo -v:q`
5. Si dispone de Unity, ejecutar el Test Runner EditMode completo sobre este mismo worktree y conservar XML/log. No ejecutar generadores ni guardar escenas principales.
6. No corregir fallos sin publicar primero el diagnóstico y solicitar ampliación de scope.

### Aceptación

- Manifiesto de archivos con propietario y propósito.
- Compilación runtime/editor con conteos observados.
- Unity EditMode con pass/fail/skipped, o `NOT_RUN` justificado.
- Lista exacta de fallos, severidad y archivos implicados.
- Cero modificaciones al producto durante la auditoría.
- Entrada final `ENTREGA_PARA_REVISION` en `AI_SESSION_LOG.md`, con rutas de evidencia y reservas liberadas.

### Prompt listo para copiar

> Toma `VDC-INT-QA-001` desde `Assets/_Projet/Documentation/TAREAS_INMEDIATAS_20261019.md`. Lee AGENTS, coordinación, últimas 180 líneas de bitácora y la vitácora narrativa. Registra reserva por append y escribe evidencia solo en `Documentation/QA/Integracion/Agente1/20261019/`. Audita las 71 entradas locales, pares asset/meta, diff y colisiones; ejecuta compilación runtime/editor y Unity EditMode completo si está disponible. No implementes ni corrijas todavía, no ejecutes generadores, no guardes escenas, no commit/push. Entrega manifiesto, resultados y fallos concretos en bitácora.

## VDC-ART-CW02-001 — Agente 2 — Corrección patrimonial de torre y memorial

**Estado:** ENTREGADA_PARA_REVISION el 20/10/2026 por Codex; variantes v4/v5 y comparativas listas, pendientes de aprobación visual del propietario.
**Rol recomendado:** Antigravity o IA de arte pixel art.  
**Modo:** arte acotado; no integrar en escena.

### Objetivo

Corregir los dos candidatos patrimoniales que actualmente tienen dictamen visual FAIL: Torre Bauer y memorial/rostro de Gabriela Mistral.

### Antes de comenzar

1. Leer `AGENTS.md`, `COORDINACION_ACTUAL.md`, `DELEGACION_CIUDAD_ACTUAL.md`, `Vicuna2026Complemento/Arte/QA/AUDITORIA_CANDIDATOS_ACTUALES_20261018.md` y `Vicuna2026Complemento/Arte/QA/CW-02/BRIEF_CORRECCION_CW-02.md`.
2. Registrar `VDC-ART-CW02-001 | [AGENTE] | RESERVA` por append en `AI_SESSION_LOG.md`.
3. Reservar únicamente nuevas variantes en `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/` y evidencia nueva en `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/20261019/`.

### Trabajo

1. Inspeccionar candidatos v3/v4 y fotos locales antes de dibujar.
2. Crear versiones nuevas con nombre nuevo; no sobrescribir v2, v3 o v4.
3. Torre: corregir proporciones, cuerpo vertical, remate almenado, reloj y lectura patrimonial según fotografía.
4. Memorial: rostro pétreo bajo y reclinado mirando hacia arriba; evitar panel vertical, busto, pedestal o fuente azul genérica.
5. Mantener pixel art premium, volumen, textura, luz arriba-izquierda, sombra de contacto y configuración Sprite/Point/None conforme al contrato del asset.
6. Crear comparativas sincronizadas candidato vs referencia con versión y hash visibles.
7. No modificar C#, escenas, prefabs, mapas, candidatos anteriores ni otros sprites.

### Aceptación

- Variantes nuevas y `.meta`, originales intactos.
- Comparativas `torre-nueva-vs-referencia.png` y `memorial-nuevo-vs-referencia.png`.
- `revision-patrimonial.md` con coincidencias, diferencias, import settings y estado `REVISADO_PARA_INTEGRACION` o `EN_CORRECCION`.
- Revisión de Codex y del propietario todavía pendiente; el agente no se autoaprueba.
- Entrada final `ENTREGA_PARA_REVISION` en `AI_SESSION_LOG.md` y reservas liberadas.

### Prompt listo para copiar

> Toma `VDC-ART-CW02-001` desde `Assets/_Projet/Documentation/TAREAS_INMEDIATAS_20261019.md`. Lee AGENTS, coordinación, delegación de ciudad, auditoría visual y brief CW-02. Registra reserva por append. Corrige torre y memorial solo en variantes nuevas, preservando todos los originales. Entrega comparativas con fotos, versión/hash, settings y revisión escrita; no integres escena ni cambies C#/mapa. Estado final solo `REVISADO_PARA_INTEGRACION` o `EN_CORRECCION`, pendiente de Codex/usuario. Sin commit/push.

## Regla común

Los dos agentes deben separar `IMPLEMENTADO`, `PROBADO` y `PENDIENTE_VISUAL`. Ninguno puede hacer commit o push, cerrar Unity ajeno, sobrescribir entradas de bitácora ni declarar el juego o la ciudad terminados.
