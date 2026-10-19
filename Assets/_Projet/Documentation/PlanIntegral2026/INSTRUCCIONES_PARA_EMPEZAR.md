# GUÍA DE USO — VILLA DEL CHEF 2026

## ¿Qué es este paquete?
Plan de implementación y documentación de diseño a partir de seis documentos Word originales, AGENTS.md y revisión de `seba5010/My-project` en las ramas `main` y `feature/gravitas-full-integration` (corte 16-10-2026). No es un parche de Unity ni certifica compilación, pruebas visuales o Android. No realiza commits ni push.

## Orden para abrir el material
1. `VILLA_DEL_CHEF_PLAN_MAESTRO_2026.docx`: visión y propuesta extensa en Word (38 páginas).
2. `00_LEEME_Y_DIAGNOSTICO.md`: evidencias verificadas, contradicciones, grado de certeza.
3. `documentacion/11_SPRINT_DE_ARRANQUE_PASO_A_PASO.md`: cuál es el primer trabajo ejecutable de los agentes.
4. `documentacion/01_PLAN_MAESTRO_DE_DESARROLLO.md`: 15 fases con dependencias y puertas de calidad.
5. `Assets/_Projet/Documentation/BACKLOG_MAESTRO_ACTIVO.md`: backlog vigente. `documentacion/06_BACKLOG_PRIORIZADO.md` y `datos/BACKLOG_TRAZABILIDAD.csv` son registros históricos y no certifican estados actuales.
6. `documentacion/03_ESPECIFICACION_DE_SISTEMAS.md`: arquitectura y contratos de juego.
7. `documentacion/02_BIBLIA_NARRATIVA_Y_MISIONES.md` y `documentacion/10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md`: campaña y trasfondo propuestos; requieren canonizar.
8. `documentacion/05_PLAN_QA_Y_PRUEBAS.md`: casos de prueba de caja negra/blanca, PlayMode y dispositivo.
9. `documentacion/04_PROTOCOLO_SUBAGENTES_BITACORA.md`: quién hace qué, verificación y registro de avances.
10. `documentacion/08_REGISTRO_DECISIONES_Y_CONFLICTOS.md`: cuestiones abiertas y precedencia de fuentes.
11. `07_PROMPT_MAESTRO_PARA_ANTIGRAVITY.md`: texto listo para delegar a Antigravity, Gravitas, Copilot u otro agente.
12. `documentacion/09_INDICE_DE_FUENTES_Y_COBERTURA.md`: índice para localizar apartados de Word.

## Procedimiento recomendado
A. Hacer copia o abrir una rama de trabajo local; confirmar HEAD y `git status`. No mezclar el paquete directamente con cambios de escena que ya estén en progreso.  
B. Colocar el paquete en un área documental del proyecto (ej. `Docs/PlanIntegralVillaChef2026/`) sin reemplazar los documentos existentes de Unity ni su `AGENTS.md`. Los originales se guardan aquí como **fuentes de consulta**.  
C. Dar al agente el contenido completo de `07_PROMPT_MAESTRO_PARA_ANTIGRAVITY.md`. Debe empezar con auditoría F00 y luego cocina F01, no saltar al mundo abierto.  
D. El agente debe consultar los Word originales y decisiones del creador, no inferir reglas únicamente de este plan.  
E. Antes de cada cambio exigir contrato de tarea, scope de archivos, criterio, test y reversibilidad.  
F. Las bitácoras deben identificar evidencia real. `EN_CÓDIGO` no equivale a `PLAYMODE_PASS`; `PLAYMODE_PASS` no equivale a `DEVICE_PASS`.  
G. Conforme a AGENTS.md adjunto, **no hacer commit o push hasta revisión visual y autorización expresa del propietario**.

## Resultado esperado del primer hito
Un primer servicio completo: prólogo y avatar → cocina y receta → proveedor si falta ingrediente → mesa/grupo → plato → entrega → pago → limpieza → cierre → guardado/reanudación → prueba Android y aprobación visual de interfaz. No declarar release antes de la ejecución verificable.

## Nota de canon
Los sistemas y escenas descritos en los Word originales son fuentes de diseño; las propuestas narrativas creadas en esta carpeta no son canon automático. La investigación unificada de Vicuña 2026 corrige versiones patrimoniales antiguas: restaurante en una sola cuadra frente a plaza, con proveedores vecinos, plaza escenográfica y mundo abierto posterior.
