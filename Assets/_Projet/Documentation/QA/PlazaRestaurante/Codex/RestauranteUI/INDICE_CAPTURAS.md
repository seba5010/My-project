# Índice de capturas y protocolo para agentes

## Conjunto actual

**Run `20261018T230536Z-4545a0`: PASS57 funcional, 18 capturas, cero errores durante el recorrido, salida 0.** [Catálogo con escena, resolución y fecha UTC](Runs/20261018T230536Z-4545a0/CAPTURAS.md). [Auditoría visual del pie corregido](Runs/20261018T230536Z-4545a0/AUDITORIA_VISUAL_AGENTE.md). [Resumen legible por herramientas](ENTREGA_ACTUAL.json).

## Conjunto anterior conservado

[Run `20261018T225955Z-52828e`](Runs/20261018T225955Z-52828e/CAPTURAS.md): PASS56 funcional, **FAIL visual por contraste del pie**. Su informe y sus imágenes se preservan sin convertirlos retrospectivamente en PASS. `restaurant-staff-before-fix.png` documenta las letras gigantes de una etapa todavía anterior.

Los PNG/JSON sueltos históricos de esta carpeta y de `.gravitas/sessions/vicuna2026-restaurante-ui/` no forman una entrega actual. No mezclar imágenes/resultados de intentos distintos.

## Cómo analizar y registrar hallazgos

1. Leer el resultado y la auditoría del mismo run. RUNNING puede indicar una ejecución incompleta; no autoriza aprobación.
2. Abrir con `view_image` los PNG enlazados en su catálogo. Cada fila identifica archivo, escena, resolución y UTC; `capture-manifest.json` conserva SHA256.
3. Registrar en AI_SESSION_LOG.md: runId, archivo exacto, escena/resolución, hallazgo, gravedad y responsable propuesto. Distinguir UI, datos de personajes y arte urbano.
4. Reservar archivos antes de corregirlos. Preservar la evidencia anterior; una corrección requiere un nuevo run y un nuevo informe.

Cada ejecución futura del arnés escribe `.gravitas/sessions/vicuna2026-restaurante-ui/runs/<runId>/`. Los punteros `latest-run.json` y `latest-passing-run.json` indican intento actual y último PASS técnico. Publicar los resultados terminados en `Runs/<runId>/` con PNG, metadatos, fuentes, log y revisión. Un PASS técnico no sustituye la inspección visual.

GameView comprobado: 1600×900 y 540×960. No equivale a prueba física móvil ni a aprobación de toda la ciudad.
