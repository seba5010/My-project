# Auditoría visual independiente — 20261018T225955Z-52828e

Responsable: Codex / capturas_ui_audit. Revisión sólo lectura del producto; únicas escrituras: este informe y entrada añadida a AI_SESSION_LOG.md. No se abrió Unity, no se editaron C#/arte/escenas y no se mezclaron PNG raíz o históricos.

Fuente: unity-ui-result.json del mismo directorio. Unity 6000.6.2f1; inicio 2026-10-18T23:00:10.8705613Z. El JSON informa PASS, 56 comprobaciones, 18 capturas y 0 errores del recorrido. Es un resultado funcional del arnés; el veredicto visual se detalla por separado.

## Capturas inspeccionadas con view_image

Todos los archivos siguientes pertenecen exclusivamente a `D:\escritorio\My project\.gravitas\sessions\vicuna2026-restaurante-ui\runs\20261018T225955Z-52828e\`. Fechas UTC tomadas de captureMetadata; en Santiago corresponden al 18/10/2026, aproximadamente 20:00.

| Archivo | Hora UTC del 18/10/2026 | Resolución |
|---|---|---|
| phone-dish-menu-desktop.png | 23:00:31.4688178Z | 1600×900 |
| phone-home-portrait.png | 23:00:33.0334426Z | 540×960 |
| restaurant-staff-desktop.png | 23:00:36.9900308Z | 1600×900 |
| restaurant-staff-selection-portrait.png | 23:00:38.0436458Z | 540×960 |
| main-menu-portrait.png | 23:00:43.2352214Z | 540×960 |
| main-menu-options-portrait.png | 23:00:43.8256674Z | 540×960 |
| main-menu-credits-portrait.png | 23:00:44.7415905Z | 540×960 |

## Resultado visual

1. **Pendiente material actual: contraste de la franja inferior de ubicación.** En las tres capturas verticales del menú, “Vicuña, Valle del Elqui” aparece casi blanco sobre crema y es prácticamente ilegible. La franja sí cubre el antiguo “Toca para comenzar”. Corregir el contraste de su texto y verificar mediante una nueva captura identificada; PASS56 no detecta este defecto de color.
2. **Carta mejorada.** Se ven completos Anticuchos Parrilleros Criollos, Arroz con Leche Cremoso y As Italiano, con imágenes mayores y nombre/precio/estado dentro de sus tarjetas. Se asoma el cuarto plato por el borde del viewport, coherente con una lista desplazable. El objetivo de tres platos completos se cumple en esta captura; no hay prueba visual aquí de todos los motivos de bloqueo largos ni de Carta vertical.
3. **Inicio vertical conservado.** Se ven marco completo, seis apps, galería de tres platos, cita y saldo, sin recortes del contenido observado.
4. **Personal mejorado.** Marco dorado/madera y botones con volumen visibles; título y contenido dentro del panel. En selección vertical desapareció el rectángulo blanco sin candidato y permanecen legibles los controles. No se observa regresión de texto gigante ni salida de la ventana fuera de pantalla.
5. **Subpaneles del menú mejorados.** Opciones y Créditos no dejan ver SALIR ni los botones del menú inferior. Contenido y VOLVER caben en las capturas. La franja de ubicación hereda el defecto de contraste del punto 1.

## Pendiente externo conocido, separado de regresiones UI

La tarjeta **Belial** continúa mostrando una hoja/tira en miniatura en restaurant-staff-selection-portrait.png. Es el problema de referencia/ingesta ya documentado y asignado a datos/frames externos; esta auditoría no lo atribuye a la compactación de Carta ni al acabado de Staff. No se aprobaron ni modificaron sprites de personajes. La revisión de Friends ambientales del fondo también conserva su tarea externa; estas siete capturas no certifican su animación completa.

VERDICT: FAIL — queda por corregir el contraste del texto en la nueva franja de ubicación. Carta/Inicio/Personal y ocultación de botones subyacentes mejoran en el conjunto inspeccionado; Belial permanece como incidencia externa conocida. No equivale a un fallo de las 56 comprobaciones funcionales.
