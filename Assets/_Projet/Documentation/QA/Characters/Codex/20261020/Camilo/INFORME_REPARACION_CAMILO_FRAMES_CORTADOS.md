# Reparación de Camilo — Frames recortados

Fecha: 2026-10-20  
Responsable: Codex  
Estado: `ENTREGADA_PARA_REVISION_USUARIO`

## Hallazgo confirmado

La captura del propietario muestra seis poses enumeradas como 42–47 en su visor. En el contrato canónico 4x16 del proyecto corresponden a los frames 50–55 de Camilo.

La auditoría alfa de los 64 PNG confirmó que todos apoyaban los pies en la misma línea (`bottom=119`), pero existía una discrepancia anatómica real:

- Frames 52–55: alturas de solo 88, 92, 95 y 95 px.
- Frames vecinos 48–49 y 56–58: altura estable de 107 px.
- Frames 50–51: 116 y 115 px, demasiado altos respecto del bloque de acciones vecino.

Los frames 8, 11 y 36 miden 99 px por variación normal de marcha/espalda; conservan cuerpo completo, pies y cabeza, y no presentan el defecto de corte observado.

## Reparación aplicada

- Se recrearon únicamente los frames canónicos 50–55.
- Los seis usan canvas RGBA de 128x128 px.
- Altura corporal uniforme: 107 px.
- Cabeza: `top=13` en los seis frames.
- Línea de pies: `bottom=119` / baseline Unity `y=8`.
- Las poses de caja mantienen piernas y zapatos visibles; no hay anclaje de cintura al suelo.
- Se preservaron sin cambios visuales los otros 58 frames.
- Se reconstruyeron la hoja normalizada, referencias del `CharacterSO` y Animator normal de Camilo.

## Evidencia

- Tira visual de los 64 frames: `qa_strip_camilo_repaired.png`.
- Métricas por frame: `camilo_frame_metrics.csv`.
- Fuente de los seis reemplazos: `Assets/_Drop/camilo_frames_50_55_source.png`.
- Hoja runtime: `Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnormal_normalized.png`.
- Frames individuales: `Assets/_Projet/Generated/CharacterFramesV2/camilo/050.png` a `055.png`.

Resultado métrico final: 64/64 frames con baseline válido y 64/64 con altura mínima válida (`>=99 px`). Los frames 48–58 forman ahora un bloque visual continuo de 106–107 px.

## Validación Unity

- Reparación: PID `31140`, inicio `04:10:51 -03:00`, salida `0`, duración aproximada `41,7 s`, más `2 s` antes de leer el log.
- Resultado: `CAMILO_ONLY_PASS` y `CAMILO_50_55_PASS`.
- EditMode focal: PID `13436`, inicio `04:16:04 -03:00`, salida `0`, duración aproximada `61,8 s`, más `2 s` antes de leer XML/log.
- Tests: `2/2 PASS`, `0` fallos, `0` omitidos.
- Se respetó exclusión mutua de Unity; se esperó la suite del PID `29768` antes del test focal.

## Decisión

La aprobación visual anterior de Camilo queda reemplazada por esta revisión. La corrección está técnicamente validada y queda pendiente únicamente de aceptación estética del propietario sobre `qa_strip_camilo_repaired.png`.

No se ejecutó commit ni push.
