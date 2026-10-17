# Instrucción de implementación para Antigravity / Gravitas — Teléfono de la Villa

Lee PRIMERO `AGENTS.md`, `Assets/_Projet/Documentation/ROADMAP.md`, `AI_SESSION_LOG.md`, `KNOWN_ISSUES.md`, `TECHNICAL_DECISIONS.md` y `Documentation/ESPECIFICACION_FUNCIONAL_TELEFONO.md` de este paquete.

## Objetivo
Integrar el módulo **VillaPhone** de manera no destructiva en la escena `02_Restaurant` y convertirlo en una funcionalidad visible, usable, probada y documentada. Comportamiento: pestaña **TELÉFONO** abajo a la derecha, panel deslizante, Tienda online con ingredientes reales, entrega directa y por paquetes persistentes, accesos oficiales a música, chat local con estructura futura social y perfil del chef. **No** cambiar el juego a mundo abierto, no tocar la plaza, no inventar gemas, no alterar sprites existentes.

## Reglas obligatorias
- Modo Gravitas: plan, reconocimiento, evaluación de impacto, implementación acotada y verificación postcambio.
- Trabajar exclusivamente con evidencia real del checkout y la versión Unity de la máquina.
- Usar `install_phone.py --check` antes de `--apply`; si hay archivos del mismo nombre con contenido diferente, **DETENER** sin sobrescribir.
- Prohibido hacer commit o push antes de capturas visuales de QA y autorización expresa del propietario, conforme a `AGENTS.md`.
- Nunca marcar PASS una prueba que no se ejecutó. Nunca afirmar música Spotify/YouTube dentro del juego si solo se abren enlaces.
- Si `AGENTS.md` cambió, primero reportar diferencia.

## Roles de subagentes (si Gravitas permite delegación)
- **Coordinador / director:** revisa alcance, criterios de aceptación y cumplimiento del proyecto.
- **Programador Unity:** adapta e instala componentes al proyecto real, sin romper SaveManager, InventoryManager, EconomyManager ni HUD.
- **Diseñador UI/UX:** inspecciona Game View real, corrige tamaño, tipografía, brillo, contraste, perspectiva/cozy y safe area; prohíbe visuales planos rudimentarios.
- **QA / adversarial tester:** ejecuta EditMode, PlayMode, Android, compra directa, paquete, doble click, reinicio, saldo insuficiente y pérdida de persistencia; solicita repro si falla.
- **Narrativa y social:** diseña mensajes de NPCs y esquema futuro de chat sin fingir funcionamiento de red.
- **Documentalista:** actualiza bitácora, matriz de trazabilidad y ROADMAP con estados exactos.

## Secuencia de desarrollo
1. **Diagnóstico**: comprobar nombre de escenas, EventSystem, Inputs, prefabs HUD, Theme sprites, SaveData v5, stock/catalog y permisos del proyecto.
2. **Impacto**: recopilar los paths modificados. Mantener copia de SaveData y SaveManager. No tocar arte no solicitado.
3. **Instalación mínima**: incluir scripts, parchear campos persistentes, arrancar Unity, corregir errores de compilación si existen.
4. **Integración visual**: comprobar pestaña en (derecha, abajo), transición abierta/cerrada, interacción touch PC y Android; adaptar al sistema de tema existente en vez de placeholders.
5. **Economía**: validar precios/moneda CLP, cantidad, niveles de ingredientes, inventario y transacciones.
6. **Paquetes**: probar UTC offline, claim idempotente y punto físico opcional con arte autorizado.
7. **Música**: enlaces oficiales, audio interno de AudioManager, pruebas de app background; no descarga ni reproducción no autorizada.
8. **Chat y perfil**: comprobar mensajes locales, guardado, no envío real y campos del protagonista.
9. **QA**: 5 pruebas de reglas + pruebas E2E del README, tests de regresión del restaurante + QA visual aprobado.
10. **Documentación**: registrar resultado, evidencia, bloqueos, discrepancias y siguientes tareas; sin falsear verificados.

## Bucle de corrección
Si una prueba falla: guardar log y repro preciso; identificar raíz con archivos/líneas; formular hipótesis; aplicar la corrección más acotada; ejecutar prueba afectada + regresión; actualizar bitácora. No reintentar ciegamente la misma operación ni detenerse declarando finalizada una fase incompleta. Si requieren una decisión estética o plataforma que el propietario aún no aprobó, pedir revisión y mantener estado BLOCKED/PENDING_OWNER_VISUAL_QA.

## Salida exigida
Tabla con requisito -> archivo -> estado [static | playmode | android | visual pending] -> evidencia -> riesgo -> siguiente acción. Al terminar, mostrar pantallazo o video real del juego, resultados de test y propuesta de commit sin ejecutarlo hasta permiso expreso.
