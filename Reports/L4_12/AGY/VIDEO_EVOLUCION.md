# Informe VIDEO_EVOLUCION — Proyecto `evolucion_v1`

## Resumen
Se creó el proyecto HyperFrames vertical (`1080×1920`, 30 fps) en `video de introduccion/evolucion_v1/` mediante el script generador `construir_evolucion.py`, reutilizando el estilo visual (`Fredoka-Bold.ttf`, placas y tipografía de contorno oscuro/dorado), música (`hora_pico.mp3`) y SFX de `gameplay_v1` y `trailer_maestro`.

## Estructura del Video (`40.17 s` en timeline / `40.20 s` en render)
1. **`arranque` (`0.00 – 4.68 s`)**: Titular **3 MESES DE DESARROLLO / EN 40 SEGUNDOS**, insignia **DÍA 1**, fecha inicial **21 SEP 2026** y la captura más antigua (`Reports/DayNightVisualQA/0900_dia.png`).
2. **`evolucion` (`4.68 – 17.94 s`)**: Secuencia cronológica rápida de 12 capturas ordenadas por fecha de modificación desde **21 SEP 2026** hasta **23 DIC 2026**, con contador de fecha sincronizado y barra de progreso.
3. **`comparacion` (`17.94 – 27.30 s`)**: Comparación lado a lado **ANTES** y **DESPUÉS** de la **Cocina** (`0900_dia.png` recortado vs `03_cocina.png`) y del **Comedor** (`comedor_clientes_dueno_2026-12-17.png` vs `15_comedor_fragmentos.png`).
4. **`gameplay` (`27.30 – 34.32 s`)**: Reproducción del borrador de gameplay (`video de introduccion/gameplay_v1/renders/borrador_v2.mp4` copiado a `assets/clips/gameplay_borrador.mp4`).
5. **`cierre` (`34.32 – 40.17 s`)**: Espacio reservado para `assets/logo.png` (al no existir aún, muestra el texto estilizado **VILLA DEL CHEF**), **PRÓXIMAMENTE / PC Y CELULAR**, los 5 personajes celebrando sin tapar sus logos y fundido final.

## Reglas y Restricciones Verificadas
- Sin voz IA.
- Todas las capturas seleccionadas fueron inspeccionadas visualmente: sin textos prohibidos, sin chats ni datos personales, y sin tapar logos de la ropa de los personajes.
- Sin modificaciones fuera de `video de introduccion/evolucion_v1/` (salvo este informe).
- Caché temporal (`TEMP`/`TMP`) redirigida a `D:` durante `check`, `snapshot` y `render` y limpiada tras finalizar (disco `C:` sin caches grandes).

## Validación y Render
- **`hyperframes check --json`**: `ok: true` (`lint`: 0 errores, 4 advertencias menores de densidad de tracks; `runtime`: 0 errores; `layout`: 0 errores; `contrast`: 19/19 aprobados; `craft`: 0 errores, 0 advertencias; `audio`: 0 errores).
- **`hyperframes snapshot --at 2.0,6.0,12.0,20.0,25.0,30.0,36.5`**: 8 frames generados e inspeccionados en `.hyperframes/artifacts/snapshots/104eeed4-8581-49fa-9faf-c84c7d564fcf/`.
- **Render (`renders/borrador.mp4`)**: Verificado con `ffprobe` (`1080×1920`, `30 fps`, pistas de video + audio, `40.20 s`, `21,910,711` bytes).

## Cómo agregar el logo final
Colocar el archivo en `video de introduccion/evolucion_v1/assets/logo.png` y volver a ejecutar:
```powershell
"../motor_video/.venv/Scripts/python.exe" construir_evolucion.py
```

---

## Revisión v2 (`renders/borrador_v2.mp4`)

### Cambios realizados en `construir_evolucion.py`
1. **Comedor Antes y Después (`comparacion`, `17.36 – 22.04 s` en v2)**:
   - Se reemplazó la disposición angosta lado a lado (`472×1050` con `object-fit: cover`, que recortaba el pasillo central vacío) por tarjetas horizontales apiladas arriba/abajo (`972×540` cada una).
   - `ANTES`: `Reports/QA_Capturas/comedor_clientes_dueno_2026-12-17.png`.
   - `DESPUÉS`: `Reports/QA_Capturas/15_comedor_fragmentos.png` recortada estrictamente al comedor (`2%..98%` ancho, `0%..92%` alto), mostrando las **4 mesas de madera con sus sillas** completas sin el borde de cocina. *(Nota: en `Reports/` no existe una captura reciente del 22-23 dic con clientes sentados en las 4 mesas; se usó la captura más reciente del comedor completo).*
2. **Cocina Antes y Después (`comparacion`, `12.68 – 17.36 s` en v2)**:
   - Con el mismo formato apilado `972×540` (`ANTES` arriba / `DESPUÉS` abajo), la cocina antigua (`0900_dia.png` recortado) y la cocina final 16×6 (`03_cocina.png` recortado sin la franja negra inferior) se ven de extremo a extremo con todas sus estaciones.
3. **Evolución Diaria más rápida y centrada en el restaurante (`evolucion`, `4.68 – 12.68 s`)**:
   - Se amplió a **16 capturas cronológicas** con cortes rápidos de **0.50 s** por captura (`8.00 s` en total) y el contador de fecha + barra de progreso corriendo en sincronía.
   - Se eliminaron las pantallas de tienda (`tienda_maqueta.png`) y de catálogo de muebles (`muebles_redisenados.png`), priorizando capturas completas del restaurante (cocina, comedor y fachada) y dejando **únicamente 1 captura de interfaz** (`g05_telefono.png`).

### Estructura v2 (`34.91 s` en timeline / `34.93 s` en render)
1. **`arranque` (`0.00 – 4.68 s`)**
2. **`evolucion` (`4.68 – 12.68 s`)** — 16 capturas × `0.50 s`
3. **`comparacion` (`12.68 – 22.04 s`)** — Cocina (`ANTES/DESPUÉS`) + Comedor (`ANTES/DESPUÉS`)
4. **`gameplay` (`22.04 – 29.06 s`)**
5. **`cierre` (`29.06 – 34.91 s`)**

### Validación y Render v2
- **`hyperframes check --json`**: `ok: true` (`lint`: 0 errores; `runtime`: 0 errores; `layout`: 0 errores; `audio`: 0 errores).
- **`hyperframes snapshot --at 5.5,8.5,14.0,18.5`**: frames inspeccionados en `.hyperframes/artifacts/snapshots/1cfaa291-52bb-4050-9750-d359f2eab7b6/`.
- **Render (`renders/borrador_v2.mp4`)**: Verificado con `ffprobe` (`1080×1920`, `30 fps`, pistas de video + audio, `34.93 s`, `26,346,593` bytes).
- **Caché**: `TEMP`/`TMP` redirigidos a `D:` durante `check`, `snapshot` y `render`, y limpiados al finalizar.
