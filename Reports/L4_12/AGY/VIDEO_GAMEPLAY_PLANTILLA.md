# VIDEO_GAMEPLAY_PLANTILLA — `gameplay_v1` (Vertical 1080x1920)

## 1. Resumen del proyecto creado

- **Proyecto HyperFrames**: `video de introduccion/gameplay_v1/`
- **Script generador**: `video de introduccion/gameplay_v1/construir_gameplay.py`
- **Resolución y duración**: `1080x1920` (30 fps), **33,50 s** (rango 30–40 s para TikTok y Reels).
- **Borrador renderizado**: `video de introduccion/gameplay_v1/renders/borrador.mp4` (21,6 MB).
- **Validación**: `node C:/Users/seba5/.claude/skills/hyperframes/scripts/plugin-cli.mjs check --json` → `ok: true` (0 errores de lint, layout, contraste y audio), más 9 snapshots revisados visualmente.

## 2. Estructura de escenas (33,50 s)

| Escena | Inicio (s) | Duración (s) | Ranura de clip | Contenido |
|---|---:|---:|---|---|
| `hook` | 0,00 | 3,50 | `g01_apertura.mp4` | Gancho en < 2 s con **¡HORA PUNTA!**, viñeta de tensión y Andrea pidiendo su orden |
| `cocina` | 3,50 | 7,00 | `g02_cocina.mp4` / `g03_impacientes.mp4` | **COCINA AL TOQUE** con zoom a estaciones + **¡NO LOS HAGAS ESPERAR!** |
| `servir` | 10,50 | 4,50 | `g04_servir_cobrar.mp4` | **SIRVE** → **COBRA** con 5 monedas saltando y `coin_clink.wav` + **¡Y LA PROPINA!** |
| `platos` | 15,00 | 5,50 | — | Grilla 3×3 de **PLATOS CHILENOS** con nombre y arte pixel art del juego |
| `telefono` | 20,50 | 3,50 | `g05_telefono.mp4` / `g06_resumen_dia.mp4` | **TU TELÉFONO** (apps, tienda y resumen **MIRA CUÁNTO GANASTE**) |
| `construccion` | 24,00 | 3,50 | `g07_construccion.mp4` | **¡AMPLÍA TU LOCAL!** con las 4 tarjetas (Huerto, Terraza, Taller, Mercado) |
| `cierre` | 27,50 | 6,00 | — | **¿AGUANTAS EL DÍA?** con key art, 5 chibis celebrando, **PRÓXIMAMENTE · PC Y CELULAR** y **¡SÍGUENOS!** |

## 3. Las 7 ranuras de clips y respaldos actuales

Mientras no existan los `.mp4` reales en `video de introduccion/gameplay_v1/assets/clips/`, `construir_gameplay.py` usa automáticamente capturas recientes de `Reports/QA_Capturas/` (copiadas y preparadas en `assets/fallbacks/`) con un leve zoom lento:

| Ranura (`assets/clips/...`) | Respaldo actual (`Reports/QA_Capturas/...`) | Notas |
|---|---|---|
| `g01_apertura.mp4` | `16_cocina_runtime.png` | Zoom lento hacia la cocina |
| `g02_cocina.mp4` | `03_cocina.png` | Zoom lento hacia las estaciones |
| `g03_impacientes.mp4` | `15_comedor_fragmentos.png` | Zoom lento sobre el comedor |
| `g04_servir_cobrar.mp4` | `04_comedor_cocina.png` | Zoom lento sobre comedor y cocina |
| `g05_telefono.mp4` | `telefono/01_ShowHome.png` | Recortado al teléfono; se oculta la línea de ubicación y se reemplaza la etiqueta de la radio por `Radio` |
| `g06_resumen_dia.mp4` | `telefono/12_ShowMiDia.png` | Recortado al teléfono (Mi Día) |
| `g07_construccion.mp4` | `13_salas_expansion_bloqueadas.png` | Zoom lento sobre expansiones |

## 4. Cómo cambiar los clips y regenerar

1. Grabar o exportar los clips de gameplay (idealmente 16:9 o vertical; el contenedor hace `object-fit: cover`) y guardarlos dentro de:
   `D:\escritorio\juego creado\My project\video de introduccion\gameplay_v1\assets\clips\`
   con estos nombres exactos (puedes reemplazar solo algunos o los 7):
   - `g01_apertura.mp4`
   - `g02_cocina.mp4`
   - `g03_impacientes.mp4`
   - `g04_servir_cobrar.mp4`
   - `g05_telefono.mp4`
   - `g06_resumen_dia.mp4`
   - `g07_construccion.mp4`
2. Regenerar el proyecto HyperFrames desde `video de introduccion/gameplay_v1/`:
   ```powershell
   & "..\motor_video\.venv\Scripts\python.exe" construir_gameplay.py
   ```
   El script detecta automáticamente qué `.mp4` existen en `assets/clips/` y genera `<video>` para ellos, manteniendo el respaldo de imagen con zoom lento para cualquier ranura que siga vacía.
3. Validar con HyperFrames:
   ```powershell
   node C:/Users/seba5/.claude/skills/hyperframes/scripts/plugin-cli.mjs check --json
   ```
4. Renderizar el video final (en disco D: si `C:` tiene poco espacio temporal):
   ```powershell
   $tmp = "D:\escritorio\juego creado\My project\video de introduccion\gameplay_v1\.hyperframes\tmp"
   New-Item -ItemType Directory -Force -Path $tmp | Out-Null
   $env:TEMP = $tmp; $env:TMP = $tmp
   node C:/Users/seba5/.claude/skills/hyperframes/scripts/plugin-cli.mjs render --quality delivery --frames-cache-dir "D:/escritorio/juego creado/My project/video de introduccion/gameplay_v1/.hyperframes/cache" -o "renders/gameplay_final.mp4"
   ```

## 5. Cumplimiento de reglas

- Sin voz de IA ni `edge-tts`; música `hora_pico.mp3` + SFX reales del juego (`impact`, `cooking_sizzle`, `dish_ready`, `coin_clink`, `touch_pop`, `whoosh_a/b`, `door_open`, `level_up`).
- Sin menciones prohibidas (`Vicuña`, `valle`, `Elqui`, `Radio Elqui`).
- Sin tapar logos de ropa en los personajes.
- No se modificó ningún archivo fuera de `video de introduccion/gameplay_v1/` ni se ejecutó Unity ni comandos Git destructivos.

---

## 6. Actualización v2 (`renders/borrador_v2.mp4`)

- **Archivo renderizado**: `video de introduccion/gameplay_v1/renders/borrador_v2.mp4` (36,0 MB, 33,56 s, `1080x1920`, 30 fps, `--quality delivery`).
- **Cambios aplicados en `construir_gameplay.py`**:
  1. **Ventana de gameplay ampliada**: En `hook`, `cocina`, `servir` y `construccion`, la ventana de gameplay pasa de `1000x780` a **`1040x1150` px** (`object-fit: cover` centrado en la acción) ocupando casi todo el ancho y dejando el tercio inferior para los textos grandes (`82–94 px`), la intervención de Andrea en `hook`, los popups de propina en `servir` y las 4 tarjetas de expansión + tagline en `construccion`.
  2. **Ritmo musical y dinamismo**:
     - Cortes de escenas, transiciones internas, entradas de texto y SFX alineados a la grilla de beats de `hora_pico.mp3` desde `t=20s` (~153,85 BPM, periodo `0,39 s`; `npx hyperframes beats` devolvió `count: 0`, por lo que se calculó el beat grid sobre la envolvente de energía de `hora_pico.mp3`).
     - **Sacudida de cámara corta** en `hook` (`0,02–0,35 s`) al golpear **¡HORA PUNTA!**.
     - **Punch-in de zoom** (`scale: 1.24 → 1.02` con `expo.out`) en cada corte de escena y en el corte interno de `cocina`.
     - **Destello blanco breve** (`opacity: 0.92 → 0` en `0,20 s`) en los cambios de escena (`cocina`, `servir`, `platos`, `telefono`, `construccion`, `cierre`) y en el corte interno de `cocina`.
     - **Textos con rebote**: Entradas con `back.out(2.2)` / `back.out(1.5)` en titulares, placas y subtítulos.
  3. **Grilla de platos**: Se mantuvo intacta la grilla 3×3 de **PLATOS CHILENOS**.
  4. **Pantallas de teléfono agrandadas**: En `telefono`, cada pantalla pasa de `420x860` a **`500x1025` px** (`g05_telefono` y `g06_resumen_dia`), aumentando ~42 % su área visible.
- **Validación v2**: `check --json` → `ok: true` (0 errores de lint, layout, contraste `20/20`, craft `269` muestras y audio) + revisión visual de 10 snapshots (`1.8s` a `33.31s`).
