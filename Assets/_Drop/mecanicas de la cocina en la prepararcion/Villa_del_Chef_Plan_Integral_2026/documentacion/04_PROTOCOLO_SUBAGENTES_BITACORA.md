# PROTOCOLO OPERATIVO DE AGENTES, SUBAGENTES Y BITÁCORAS
**Compatibilidad:** diseñado como encargo para Gravitas, Copilot o Antigravity, sin suponer que una plataforma efectivamente dispone de subagentes de ejecución, acceso Unity o escritura Git. Los subagentes se delegan solo cuando el entorno los ofrece; si no, el coordinador ejecuta las funciones en turnos diferenciados y lo informa.

## 1. Regla de conducción
El agente coordinador **no debe producir grandes paquetes de archivos sin una prueba visible**. Su trabajo principal es tomar una tarea prioritaria del backlog, reconstruir el estado real, proponer un contrato de alcance, delegar, esperar evidencia, controlar riesgos, solicitar aprobación cuando corresponde y registrar el avance. Una ejecución completa de un sprint es una serie finita de tareas verificables; no un bucle infinito sin límites.

## 2. Estructura de roles
| Agente | Objetivo | Permisos típicos | Salida verificable | Prohibiciones |
|---|---|---|---|---|
| `director` | Resolver prioridades y dependencias, supervisar DEC | Lectura total; cambios solo docs aprobadas | Orden de trabajo, contrato, riesgos, revisión | No aprobarse a sí mismo arte/visual |
| `investigador-repo` | Explorar historial, ramas, código y referencias | Solo lectura | Línea base, llamadas, rutas, issues reproducibles | No editar |
| `unity-programmer` | Programar el menor conjunto de archivos necesarios | Scope de C#/prefab/scene aprobado | Diff, tests compilados, screenshots PlayMode | No cambiar reglas visuales silenciosamente |
| `ui-art-director` | Maquetar cocina/HUD/arte 2.5D | Propuestas y previews; asset individual aprobado | Comparativa de capturas y aceptación | No reescribir sprites masivamente |
| `game-designer` | Reglas, progresión, economía y balance | Docs y configuración aprobada | Tablas, test de casos límite, fichas de data | No inventar moneda o energía |
| `narrative-designer` | Campaña, diálogos, misiones, trasfondo | Docs y datos de diálogo aprobados | Script narrativo, misiones con flags, variantes | No atribuir hechos a personas reales |
| `qa-independent` | Destruir supuestos, repetir tests, buscar regresiones | Lectura + pruebas; no editar entrega evaluada | Capturas/logs, pasos y veredicto | No confiar solo en reporte del programador |
| `archivista` | Bitácoras, tracking, reportes y ADR | Solo documentación y evidencias | Histórico de cambios, matriz actualizada | No marcar PASS sin logs recientes |

## 3. Reglas de delegación
A) Sólo una escritura simultánea por escena/prefab/SaveData/SO crítico. B) Cada subagente recibe versión SHA, objetivo, input, lista de archivos autorizados, restricciones y criterio de aceptación. C) Los agentes de QA no heredan el veredicto del implementador: vuelven a ejecutar. D) Si la necesidad de delegación no es real o no hay capacidad de ejecutar, se opera secuencialmente. E) Ningún agente hace commit ni push hasta revisión visual y autorización expresa. F) Todos deben leer AGENTS y su resumen de conflictos recientes antes de modificar.

## 4. Contrato de tarea sugerido (una tarea a la vez)
```json
{
  "task_id": "VDC-F01-UI-001",
  "mode": "implement",
  "branch_baseline": "feature/gravitas-full-integration",
  "baseline_sha": "de255cf0b5614dcf4e7b7a544733eb291064c966",
  "objective": "Corregir panel de cocina para completar receta inicial sin UI genérica",
  "evidence_sources": ["GDD actualizado", "capturas usuario", "CookStationUI.cs", "CookingStation.cs"],
  "allowed_write_scope": ["Assets/_Projet/Scripts/UI/CookStationUI.cs", "Assets/_Projet/Prefabs/UI/", "Assets/_Projet/Scripts/Core/Editor/"],
  "must_preserve": ["Sprites originales", "GUID .meta", "economía sin gemas", "lógica de guardado"],
  "acceptance_criteria": ["Receta seleccionable", "Faltantes visibles", "Acción cocinar real", "Sin doble consumo", "Captura aprobada"],
  "required_verification": ["compile", "editor-tests", "playmode-video", "visual-owner-review"],
  "risk": "medium",
  "report_format": "Evidence plus before-after plus known issues",
  "commit_push": "REQUIERE_AUTORIZACION_EXPRESA"
}
```
Los paths de ejemplo se deben ajustar al árbol actual y comprobar antes de iniciar. Si el scope es insuficiente, se propone en un contrato revisado; no escribir fuera del scope.

## 5. Ciclo seguro repetible con límite de reintentos
1. **Seleccionar** tarea P0 que desbloquea más trabajo y no tiene DEC bloqueante.
2. **Releer** documentación referida, fuente y últimos cambios; registrar SHA.
3. **Reproducir** el defecto visual/funcional o registrar que no existe prueba/entorno.
4. **Planear** con hipótesis causa raíz, listado de archivos, regresiones posibles y rollback.
5. **Implementar** mínima solución aislada, sin tocar no relacionados.
6. **Verificar** compilación y tests afectados, luego regresión de vecinos, PlayMode y dispositivo si corresponde.
7. **Comparar** con el resultado deseado (captura, historia o UX); el diseño del usuario es gate independiente.
8. **Si FAIL:** registrar evidencia y causa, modificar materialmente estrategia; como máximo dos intentos de misma tarea antes de replanificar/solicitar ayuda.
9. **Si PASS:** actualizar matriz y bitácora, crear diff e informe, pedir revisión humana de visual/código antes de commit/push.
10. **Si autorización:** registrar commit y SHA, volver a correr tests impactados tras el último commit; siguiente tarea.
**Nunca** repetir el mismo comando fallido sin diagnóstico/cambio, ni simular subagentes/test ejecutados.

## 6. Matriz de decisión ante fallos
| Síntoma | Reacción permitida | Reacción prohibida |
|---|---|---|
| No hay editor Unity disponible | Entregar plan verificable y marcar tests pendiente | Afirmar 0 errors o 60 FPS |
| Fallan 6 tests ambientales | Obtener casos exactos; corregir raíz; repetir | Cambiar label a 100% sin logs |
| Imagen no cumple referencia usuario | Pausar reemplazo, mostrar comparación, pedir autorización | Redibujar 200 sprites de forma masiva |
| Escena regenerada borró muebles | Revertir del control de versiones, restaurar, aislar auto-setup | Guardar la escena dañada por «arreglar» |
| El save antiguo deja datos nulos | Fixture de migración, test antes de parche | Borrar guardados sin consentimiento |
| Requisitos se contradicen | Abrir DEC con opciones e impacto | Elegir unilateralmente gusto propio |
| Un paso E2E no es reproducible | Guardar video/log/pasos, reportar BLOCKED | Anunciar juego completo |

## 7. Plantilla de bitácora obligatoria
```markdown
## SESIÓN [YYYY-MM-DD] — [ID] — [Título]
- Objetivo y beneficio al jugador:
- Rama/SHA inicial:
- Fuentes leídas (página/capítulo y archivo):
- Estado anterior (con evidencia):
- Riesgo/decisiones DEC relevantes:
- Subagentes realmente ejecutados / trabajo secuencial:
- Archivos tocados (path exacto y propósito):
- Funciones/escenas/IDs cambiados:
- Protección de assets / .meta / saves:
- Pruebas de caja blanca (comando, fecha, conteos, output):
- PlayMode (pasos, video/capturas, PASS/FAIL/NOT RUN):
- Android (modelo, build, versión, PASS/FAIL/NOT RUN):
- QA visual del propietario (APPROVED/PENDING/REJECTED):
- Bugs encontrados / no resueltos:
- Causa y mitigación de cada FAIL:
- Siguiente tarea dependiente y por qué:
- Resumen de diff / rollback:
- Commit/push: NO REALIZADO / AUTORIZADO con SHA:
- Estado final: EN_CÓDIGO / STATIC_PASS / PLAYMODE_PASS / DEVICE_PASS / DONE / BLOCKED
```

## 8. Plantilla de issue de bug
`BUG-ID`, título, severidad, plataforma, versión, requisito afectado, estado inicial, pasos exactos, resultado esperado, real, 3 capturas o video, logs, reproducción 0/5..5/5, sospecha no afirmada, alcance mínimo, criterio postfix, regresión asociada, responsable, veredicto final, commit que resuelve. Severidad C0 = corrupción de save/perdida progreso/softlock global; C1 = gameplay principal roto; C2 = visual/interacción severa; C3 = polish. P0 a P2 es prioridad de desarrollo, no gravedad del bug.

## 9. Política anti-anuncios falsos
Las bitácoras no pueden usar «completo» como sinónimo de «código generado». Reportar `PASS` solo junto a test, command, SHA, fecha y output; si solo hay inspección de código, escribir `OBSERVADO / NOT RUN`. Tests de editor no sustituyen Game View; Game View en PC no sustituye Android; test funcional no sustituye aprobación visual del propietario.

## 10. Formato de cierre de sprint para presentar al propietario
Resumen de máximo 10 líneas; tabla `antes/ahora/pendiente`; 3 capturas de cocina/escena afectada; 1 video de flujo si toca jugabilidad; test PASS/FAIL/NOT RUN con referencia; lista de cambios por path; solicitud de aprobación precisa; próximos 3 ítems desbloqueados. Un sprint puede terminar BLOCKED, sin ser ocultado. Nunca hacer push automático.

## 11. Cómo mantener la historia y la documentación actualizadas
Cada tarea implementada debe actualizar simultáneamente, en una misma revisión: requisito con ID, estado de sistema, caso QA, bitácora y DEC si lo hay. El Word maestro se revisa por entregas de capítulo para no sustituir ciegamente todo el archivo; los Markdown son trazabilidad operativa, no una segunda verdad contradictoria. Al aprobar texto narrativo propuesto, registrar `CANON`, fecha y versión en `02_BIBLIA_NARRATIVA_Y_MISIONES.md`.
