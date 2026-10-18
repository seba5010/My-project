# Auditoría visual del pie de ubicación — 20261018T230536Z-4545a0

Responsable: Codex / capturas_ui_audit. Alcance limitado a legibilidad/contraste del pie de ubicación en tres capturas del presente run. Inspección mediante view_image; sin cambios al producto ni operación de Unity.

Directorio exclusivo de evidencia: `D:\escritorio\My project\.gravitas\sessions\vicuna2026-restaurante-ui\runs\20261018T230536Z-4545a0\`.

| Archivo inspeccionado | Fecha/hora UTC según captureMetadata | Resolución |
|---|---|---|
| main-menu-desktop.png | 2026-10-18T23:06:15.7507278Z | 1600×900 |
| main-menu-portrait.png | 2026-10-18T23:06:18.0460528Z | 540×960 |
| main-menu-options-portrait.png | 2026-10-18T23:06:18.6372532Z | 540×960 |

En las tres capturas, **“Vicuña · Valle del Elqui” se lee completo en texto oscuro sobre crema**, centrado y separado de los bordes del marco. La frase ya no se confunde con el fondo; no se observan recortes, desbordamientos ni superposición del antiguo “Toca para comenzar” en el pie. Se mantiene legible tanto en escritorio como en vertical y mientras Opciones está abierto.

La auditoría anterior de `20261018T225955Z-52828e` dio FAIL porque el texto era casi blanco sobre crema. Esa observación permanece válida para aquel conjunto y su informe se conserva sin modificar. Las tres capturas nuevas verifican visualmente la corrección de ese defecto de contraste; no se trasladan resultados entre runs.

Evidencia funcional separada: unity-ui-result.json del presente directorio informa Unity6000.6.2f1, PASS57 comprobaciones,18capturas y0errores del recorrido. supervisor-result.json informa salida0. Source hashes y log se conservaron en el mismo directorio. No se volvió a auditar aquí el resto de las pantallas ni se midió una relación numérica de contraste.

**Límite:** este PASS visual sólo cierra el hallazgo del pie de ubicación. No certifica ni declara corregidos los Friends ambientales, Belial, sus animaciones, el arte patrimonial o la ciudad.

VERDICT: PASS — pie de ubicación completo y legible en los tres PNG exactos de este run.
