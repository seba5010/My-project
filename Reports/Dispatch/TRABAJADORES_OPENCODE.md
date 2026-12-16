# Plantilla de trabajadores opencode (aprobada por el dueño, 2026-12-16)
Fuente: benchmark Reports/Bench/resultados.csv (tarea simple; los 6 dieron conteos y URLs exactos).

| Modelo (`-model`) | Tiempo bench | Uso sugerido |
|---|---|---|
| opencode/subq-savant-1.4-free | 95 s | tareas rápidas: conteos, auditorías, listas, verificación |
| nvidia/moonshotai/kimi-k3.1-pro | 265 s | tareas medianas; ojo, se pegó en tareas largas (vigilar) |
| nvidia/stepfun-ai/step-5-preview | 314 s | documentación, fichas, revisión de specs |
| nvidia/nvidia/nemotron-3.5-lightning-30b-a3b | 376 s | evidencia/fichas, investigación de texto |
| nvidia/minimaxai/minimax-m3.1-flash | 664 s | tareas sin apuro, segunda opinión |
| nvidia/nvidia/nemotron-3.5-super-vl-120b-a12b | ~900 s | lectura de capturas/imágenes (visión), sin apuro |

Reserva (casi correcto): nvidia/qwen/qwen4-35b-a3b (agregó URLs de más).
Excluidos: laguna, nemotron-ultra, iceman, glm-flash, inkling, flint, deepseek-flash, hy4, mimo, muse-ember, tidepool, nemotron-free.

Reglas: lanzar con Reports/Dispatch/lanzar_nv.ps1 -name X -model M; rotar modelos; vigilar con timeout; tareas sin Unity ni arte; prohibido commit/push/reset/checkout/clean/borrar.
