# Plan de agentes — estado 2026-12-16 ~11:40

Plan para retomar el trabajo si se corta la sesión de Claude. Las specs están en esta misma carpeta (`Reports/Dispatch/`). Las copias de trabajo están en el scratchpad: `agy/` (Antigravity) y `nv/` (opencode).

## Reglas vigentes
- Prohibido hacer commit o push sin autorización expresa del dueño.
- **Roles:**
  - **Codex:** solo arte.
  - **Antigravity:** estructura, código y coordenadas. Solo genera arte si el dueño lo pide expresamente, como la prueba de Mike.
  - **Claude:** supervisa y aplica él mismo las correcciones finales.
- **Arte protegido:**
  - Memorial Mistral v5 y Torre Bauer v4: solo se puede cambiar su posición.
  - Lotes de comida 01 a 08: no se tocan.
- **Decisión R37:**
  - **`02_Restaurant`:** es solo el interior del edificio, con fondo negro. Las expansiones son habitaciones del mismo edificio. Los clientes entran por la puerta principal.
  - **`05_Vicuna`:** es la ciudad.
  - **Acceso:** la salida a la ciudad se desbloquea al terminar el tutorial.
  - **Clientes:** mientras el jugador está en la ciudad no llegan clientes.

## Cómo lanzar
- **Antigravity:** `scratchpad/agy/run.ps1 -name <TAREA>`. Lee `agy/<TAREA>.txt` y `regla_bitacora.txt`. El log queda en `Reports/L1_04/agy_<TAREA>.log`.
- **Codex:** agente `codex:codex-rescue` en segundo plano, con un prompt que empiece con `--write --fresh`. Incluir la línea: "AUTORIZADO Python/Pillow y generacion de imagenes; no preguntes".
- **opencode:** `nv/run.ps1 -name X -model <modelo>`.
  - El cupo gratis de opencode está agotado.
  - Alternativa: modelos NVIDIA con la clave del dueño: `nvidia/moonshotai/kimi-k3.1-pro`, `nvidia/z-ai/glm-5.3-flash`, `nvidia/qwen/qwen4-35b-a3b` y Nemotron.
  - La prueba de esos modelos quedó en la tarea br8xap8ow; revisar su resultado.
- **Después de cada entrega:**
  1. Registrar los `.cs` nuevos en los csproj (bucle de la memoria del proyecto).
  2. `dotnet build` de ambos csproj.
  3. Pasada de Unity con `scratchpad/unity_passN.ps1`: métodos batch, luego tests EditMode, luego capturas en `Reports/QA_Capturas`.

## Estado de tareas
| Tarea | Agente | Estado |
|---|---|---|
| K5 superficies Sims | Antigravity | ✅ aplicada (pasada 16) |
| PV4/PV5 plaza V3 | Antigravity | ✅ aplicada (pasada 17), 973/976 |
| R1 separar escenas | Antigravity | ✅ aplicada (pasada 18) |
| R1B patio | Antigravity | ✅ aplicada (pasada 19), 982/985. El dueño NO lo quiere; lo reemplaza R1C |
| R3REF fotos y fichas de locales | Antigravity | ✅ `FICHAS_FACHADAS_LOCALES.md` + `_Drop_Archive/ReferenciasLocales` |
| D21 script de variantes R33 | Antigravity | ✅ `Assets/_Projet/Tools/Art/r33_time_variants.py` |
| D20 auditoría del ciclo de escenas | Antigravity | ✅ aplicada y verificada en Unity (pasada 20, 1002/1005, 0 fallos) |
| MIKE_TEST chef negro | Antigravity | ✅ aprobado por el dueño (`mike/prueba_antigravity/mike_rnchef.png`) |
| MIKE_BLANCO chef blanco | Antigravity | ✅ listo (`mike/prueba_antigravity/mike_rbchef.png`, pendiente visto bueno) |
| R1C restaurante solo interior, fondo negro | Antigravity | ✅ aplicada en Unity (pasada 20) |
| R2 mapa del centro (OSM) + plaza ~60x50 | Antigravity | ✅ aplicada en Unity (pasada 20) |
| R2B ciudad completa por anillos + paraderos | Antigravity | ✅ aplicada en Unity (pasada 20) |
| D19 cargador de personalidades | Antigravity | ✅ verificada en Unity (pasada 20) |
| Pasada de Unity 20 (ORQ1) | Antigravity | ✅ completada (3 vueltas): **1002/1005** passed, **0 failed**, 3 skipped; capturas verificadas (`Reports/L4_12/pass20/RESUMEN_ORQ1.md`) |
| Pasada de Unity 21 (ORQ2) | Antigravity | ✅ completada (2 vueltas): **1002/1005** passed, **0 failed**, 3 skipped (`VDC_R2B_FULL_CITY` 7/7, `VDC_D19_PERSONALITIES` 6/6); corregida alineación de alas de `RestaurantFacade` y banca vs `Paradero_restaurante` (`Reports/L4_12/pass21/RESUMEN_ORQ2.md`) |

## Cola de Codex
Ver `COLA_CODEX.md`. Se reanuda a las 13:18, cuando se libera su límite de uso:
1. Personajes nuevos (gabriel, jerry, luis_oscar y mike): ropa de chef y hojas. Mike ya tiene el chef negro de Antigravity.
2. Fachada del restaurante en 4 etapas.
3. Bandeja vacía en todas las hojas de personajes.
4. Cocina y mesas con comida.
5. Unas 15 fachadas prioritarias desde las fichas, usando el script R33.
6. Piezas que faltan de `PIEZAS_FALTANTES_PV4.md`.

## Pendiente del dueño
- Sets de personalidad de cada personaje.
- Visto bueno de capturas y arte.
- Cualquier commit o push.

## Cadenas automáticas (lanzadas ~11:45, procesos independientes de Claude)
- **`cadena_agy.ps1`** (PID 25824). Espera a que terminen R1C y R2, luego corre en orden **ORQ1 → R2B → D19 → ORQ2**.
  - ORQ1 y ORQ2 tienen autorización del dueño para correr Unity, corregir errores y escribir su resumen en `Reports/L4_12/pass20|21/RESUMEN_ORQ*.md`.
  - Log: `Reports/L1_04/cadena_agy.log`.
- **`cadena_codex.ps1`** (PID 2788). Desde las 13:22 corre en orden **personajes + Mike → fachada del restaurante → bandeja → cocina y mesas**.
  - Si topa con el límite de uso, reintenta cada 30 minutos.
  - Log: `Reports/L1_04/cadena_codex.log`.
  - Pendiente después de esta cadena: fachadas prioritarias y piezas faltantes.
- **Modelos NVIDIA en opencode** probados y funcionando: qwen4 (3 s), nemotron-3.5-lightning (2 s), kimi-k3.1-pro (66 s), nemotron-3-ultra (270 s), glm-5.3-flash (575 s).
  - Uso: `nv/run.ps1 -name X -model nvidia/qwen/qwen4-35b-a3b`.

## Actualización 11:26
- Antigravity sin cuota (429) hasta ~13:27: R1C y R2 fallaron sin tocar nada.
- cadena_agy.ps1 v2 (PID 27404): desde 13:30 corre R1C, R2, ORQ1, R2B, D19, ORQ2 con reintento cada 30 min si no hay cuota.
- Traje blanco de Mike listo: _Drop_Archive/personajes nuevos/mike/prueba_antigravity/mike_rbchef.png (pendiente visto bueno del dueño).
- 11:27 dueño: prioridad mapa OSM. cadena_agy v3 (PID 28520): R2, R2B, R1C, ORQ1, D19, ORQ2 desde 13:30.

## Actualizacion 11:35 (opencode cubre mientras no hay cuota)
- OSM0 (Kimi K3.1 Pro): termina el paso 0 OSM que dejo Antigravity (Tools/Map/vicuna_osm_to_grid.py + OSM/). Spec: Reports/Dispatch/OSM0.txt
- D19 (Kimi K3.1 Pro): cargador de personalidades. Spec: Reports/Dispatch/D19_opencode.txt. Sacado de la cadena de Antigravity.
- EVID (Nemotron 3.5 Lightning): evidencia publica de fachadas Prioridad A -> FICHAS_EVIDENCIA_NEMOTRON.md (Claude fusiona despues).
- Lanzador: Reports/Dispatch/lanzar_nv.ps1 (escribe Reports/L1_04/nv_X.done al terminar; logs nv_X.log en UTF-16).
- cadena_agy v4 (PID 27380): espera 13:30 y los .done de OSM0 y D19 (tope 15:30), luego R2, R2B, R1C, ORQ1, ORQ2. R2.txt lleva nota de reutilizar OSM0.

## 13:26
- Kimi pegado: OSM0 y D19 detenidos sin entregar. cadena_agy v5 (PID 24920): R2, R2B, R1C, D19, ORQ1, ORQ2 desde 13:30.
- EVID (Nemotron) entregado 11:39: FICHAS_EVIDENCIA_NEMOTRON.md (12 locales, 55 de 78 campos SIN_EVIDENCIA). Pendiente fusion por Claude.
- Codex: cadena partio 13:22 (personajes v2).

## 14:02
- Codex entrego personajes v2 (16 hojas, pendiente aprobacion duenio) y fachada restaurante 4 etapas. Limite de nuevo hasta 18:20.
- cadena_codex v2 (PID 29864): desde 18:25 bandeja_elenco y cocina_mesas, 12 reintentos.
- Antigravity: R2 y R2B entregados (codigo, sin Unity); ahora R1C, luego D19, ORQ1, ORQ2.

## 15:00
- Cadena Antigravity TERMINADA: ORQ2 pass21 1002/0 fallas.
- CORR1 (Antigravity, Unity autorizado, pass22): correcciones visuales de Claude (muros habitaciones, carteles, manzanas centro con frentes llenos, captura barrios). Spec Reports/Dispatch/CORR1.txt
- Bench de 19 modelos opencode corriendo: Reports/Bench/resultados.csv (respuesta correcta: LOCALES=12, falta 08, SIN_EVIDENCIA=50, PORTADAS=10).
- EVID_B (Nemotron) corriendo.

## 16:11 PAUSA DE EMERGENCIA Antigravity (dueño)
- Detenida cadena_npc (PID 6648) antes de NPC_V2B. CALLES2 escrito pero NO lanzado (Reports/Dispatch/CALLES2.txt). No relanzar nada de Antigravity hasta que el dueño diga.
- CALLES1 terminó 16:09: pass23, 1002/1005 aprobadas, 0 fallas, 3 omitidas.
