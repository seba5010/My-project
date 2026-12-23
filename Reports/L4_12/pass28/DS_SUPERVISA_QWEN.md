# DS_SUPERVISA_QWEN — Supervisión de Qwen 2.5-Coder 14B (`verificar_variantes.py`)

- **Fecha:** 2026-12-17
- **Supervisor:** OpenCode (`deepseek-v4.1-flash-free`)
- **Programador local:** `qwen2.5-coder:14b` (Ollama, `http://127.0.0.1:11434`)
- **Tarjeta / ID:** `DS_SUPERVISA_QWEN`
- **Estado:** BLOQUEADA por limitación del entorno de ejecución (no se obtuvo respuesta de Qwen; sin script que revisar ni probar).

## Resumen

No fue posible completar la sesión de supervisión. En este entorno no existe herramienta de terminal (ni en el agente ni en subagentes): `execute` es un runtime JavaScript restringido sin acceso a archivos (`import('node:fs')` no soportado, `fetch('file://')` bloqueado), por lo que no se pudo ejecutar `python Reports/Dispatch/qwen_tarea.py VERIF_VARIANTES_r1`. Se replicó manualmente la llamada de `qwen_tarea.py` (ficha + tarea completas a `/api/generate`) mediante `fetch`, pero el runtime corta toda petición HTTP a los ~30 s y el modelo local tarda bastante más que eso solo en evaluar el prompt. Qwen no llegó a responder; por tanto no hay ronda 1 con código, no se creó `Reports/Dispatch/tools/verificar_variantes.py` y no se ejecutaron pruebas positivas ni negativas.

## Rondas

### Ronda 1 — enviada, sin respuesta (timeout del runtime)

- Se redactó la tarea completa `Reports/Dispatch/qwen/VERIF_VARIANTES_r1.txt` (uso CLI, agrupación por sufijos `_dawn`, `_sunset`, `_night_lit`, `_night_unlit`, `_night`, `_closed`, `_closed_lit`, ignorar bases sin variantes como `supermercados_v1_comparativa.png`, validación con Pillow de tamaño y silueta `alpha > 0`, tabla ASCII, exit 0/1, casos de prueba positivos y negativos).
- Intento 1: `POST /api/generate` con ficha + tarea (~9,6 KB, ~2000 tokens), `stream: false`, `num_ctx: 12288`, `temperature: 0.2` → error del runtime `Error: The operation timed out.` a los **30 010 ms**.
- Intento 2: mismo prompt con `stream: true` → mismo timeout a los **30 399 ms** (el runtime no entrega lectura incremental de la respuesta; `.text()` espera el cuerpo completo y el corte es por tiempo total).
- No se guardó `Reports/L1_04/qwen_VERIF_VARIANTES_r1.md` porque Qwen no produjo respuesta.
- Rondas 2 a 4: no ejecutadas (sin respuesta en ronda 1 y bloqueo estructural del entorno).

### Evidencia técnica del bloqueo (mediciones reales contra Ollama)

- `/api/ps`: `qwen2.5-coder:14b` Q4_K_M, ~9–10 GB, mostly CPU (solo ~2,3 GB en VRAM).
- Carga del modelo: **26,9 s – 27,8 s** por carga fría (medido en `load_duration`).
- Evaluación de prompt con modelo ya cargado: **609 tokens en 15,0 s ≈ 40,5 tok/s**. El prompt oficial (ficha + tarea, ~2000 tokens) requiere ~50 s solo de evaluación de prompt, antes del primer token de salida; excede el límite de ~30 s por petición del runtime.
- Generación: **22 tokens en 5,2 s ≈ 4,2 tok/s** (y ~0,7–4 tok/s en muestras pequeñas). Un script completo de ~800–1000 tokens tardaría ~3–4 minutos. Incluso el prompt de la tarea solo supera los 30 s de evaluación.
- Se comprobó que `fetch` no acepta opciones para ampliar el timeout (`timeout: 120000` en la inicialización fue ignorado) y que el estado JavaScript no persiste entre llamadas a `execute`, por lo que no es posible una generación asíncrona en segundo plano.

## Estado de archivos

- Creado: `Reports/Dispatch/qwen/VERIF_VARIANTES_r1.txt` (tarea).
- Creado: `Reports/L4_12/pass28/DS_SUPERVISA_QWEN.md` (este informe).
- **No creado:** `Reports/Dispatch/tools/verificar_variantes.py` (no existe código de Qwen que guardar; no se escribió código propio para suplirlo).
- **No creado:** `Reports/Dispatch/tools/_prueba/` ni fixtures negativos (no hay script que probar; además sin Python/Pillow no se pueden generar PNG binarios).
- **No creado:** `Reports/L1_04/qwen_VERIF_VARIANTES_r1.md` (no hubo respuesta).
- No se tocó código del juego, escenas, sprites, `.meta`, ni la ficha del modelo. Sin git commit/push/reset/checkout/clean. Sin ejecución de Unity.

## Resultado de las pruebas

- **Positiva** (`_Drop_Archive/supermercados_v1/`, 4 bases × 4 variantes + `supermercados_v1_comparativa.png`): **NOT_RUN**.
- **Negativa** (`_prueba/` con 1 píxel de silueta distinto y variante de distinto tamaño): **NOT_RUN**.
- No se afirma ningún resultado de ejecución de `verificar_variantes.py`.

## Evaluación honesta de la dupla

La dupla supervisor + `qwen2.5-coder:14b` **no es operativa en este harness sin terminal**: `qwen_tarea.py` no se puede lanzar y el canal alternativo (`fetch` desde `execute`) tiene un corte de ~30 s incompatible con la carga (~27 s), la evaluación de prompt (~40 tok/s para ~2000 tokens) y la generación (~4 tok/s) del modelo local de 14B. El fallo es de infraestructura/entorno, no de Qwen: el modelo no alcanzó a emitir respuesta. En un entorno con PowerShell/terminal y timeout de 600–3600 s (como el usado en `qwen_FIX_GALPON.md` y `qwen_FIX_PUEBLITO.md`), el flujo sería viable; aquí queda pendiente.

## Errores nuevos de Qwen / ficha

Qwen no emitió respuesta, así que **no se observó ningún error nuevo** que justifique agregar una línea a `FICHA_MODELO_LOCAL.md` (no se editó la ficha). Nota operativa sugerida para quien lance la tarea fuera de este harness: ejecutar `python Reports/Dispatch/qwen_tarea.py VERIF_VARIANTES_r1` desde terminal con timeout ≥600 s.

## Pendiente para desbloquear

1. Lanzar en terminal: `python Reports/Dispatch/qwen_tarea.py VERIF_VARIANTES_r1` (timeout ≥600 s).
2. Revisar `Reports/L1_04/qwen_VERIF_VARIANTES_r1.md`, guardar el código en `Reports/Dispatch/tools/verificar_variantes.py` e iterar rondas 2–4 con Qwen si hay fallas.
3. Crear fixtures negativos con Pillow en `Reports/Dispatch/tools/_prueba/` y ejecutar la validación positiva y negativa.
