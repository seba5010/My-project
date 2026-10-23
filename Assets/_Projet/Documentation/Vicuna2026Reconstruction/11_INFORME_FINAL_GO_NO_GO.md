# 11 — Informe GO / NO-GO

Fecha del corte: 2026-10-23.

## Decisión

**GO** para continuar trabajando en la escena prototipo aislada.  
**NO-GO** para reemplazar o integrar en `02_Restaurant.unity`.  
**NO-GO** para declarar la reconstrucción visual completa.

## Puertas aprobadas

- Auditoría del baseline y trabajo concurrente.
- Cartografía local cargada: 45 POI, 132 vías, procedencia OSM registrada.
- Autoridad espacial y 11 anclas.
- Copia segura del restaurante fuera de Build Settings.
- Compilación sin errores/warnings.
- 8/8 pruebas urbanas focales y 391/391 regresión EditMode.
- Patrimonio protegido intacto.

## Bloqueos para integración

- No hay terreno nuevo ni cuatro calles jugables.
- No hay medición de recorrido en PlayMode.
- Patrimonio, escenario y paisajismo aún no están integrados en el prototipo.
- No existe grafo peatonal ni validación de colliders.
- No hay capturas antes/después ni revisión visual del propietario.
- No se ejecutaron MOVE/NPC/LIGHT/SAVE/GAME sobre el prototipo.

La próxima decisión puede cambiar a GO de integración sólo cuando esos puntos tengan evidencia Unity y aceptación visual expresa.

## Corte adicional — escena alternativa funcional

**GO** para usar `02_Restaurant_Plaza` como escena de compatibilidad funcional:
replica la base jugable de `02_Restaurant`, conserva su GUID y la versión anterior
queda archivada y fuera del build.

La reconstrucción visual detallada continúa en **NO-GO**. Unificar las escenas no
demuestra terreno, calles, navegación, iluminación, capturas ni aprobación estética.
La evidencia final de esta migración está en
`12_MIGRACION_PLAZA_ALTERNATIVA.md`.
