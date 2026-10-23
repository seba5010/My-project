# 03 — Mapa de coordenadas y escalas

## Autoridad

`VicunaWorldCoordinateSystem` es la única autoridad nueva. No crea arte ni se ejecuta automáticamente sobre `02_Restaurant`. Convierte:

```text
world = transform(document - documentOrigin) × (documentMetersPerUnit / metersPerUnityUnit)
```

La calibración inicial conserva `1,5 m/unidad documental` y `1,5 m/unidad Unity`, por lo que el factor es 1. Es deliberadamente configurable y tiene prueba de ida/vuelta.

## Dimensiones P0 del prototipo

| Medida | Valor inicial | Estado |
|---|---:|---|
| Distancia entre ejes de calles | 84 unidades | B, dentro del rango objetivo 80–85 |
| Interior peatonal | 72 unidades | B, dentro del rango 68–75 |
| Margen de mundo exterior | 18 unidades por lado | C, cámara/edificios |
| Bounds jugables | -60..60 en X/Y | C, prototipo |
| Velocidad exterior | 1,8 unidades/s | C, objetivo ≈47 s para 84 unidades sin pausas |
| Zoom prototipo | 4..12; inicial 7,5 | C, validar 16:9 y 20:9 |

La velocidad no se promueve aún al juego principal. Cocina conserva su comportamiento mientras se diseñan perfiles separados.

## Anclas

| Ancla | Coordenada local inicial | Fidelidad |
|---|---:|---|
| Plaza_Center | (0, 0) | A relativa |
| Plaza_NorthBoundary | (0, 42) | A topológica |
| Plaza_SouthBoundary | (0, -42) | A topológica |
| Plaza_WestBoundary | (-42, 0) | A topológica |
| Plaza_EastBoundary | (42, 0) | A topológica |
| TorreBauer_Anchor | (-49, 49) | B |
| Iglesia_Anchor | (-24, 52) | B |
| Memorial_Anchor | (0, 0) | B |
| CulturalStage_Anchor | (17, -10) | D |
| Restaurant_Entrance_Anchor | (0, -50) | C |
| SanMartin_Crosswalk_Anchor | (-42, -18) | C |

Las posiciones B–D son puntos de prototipo, no afirmaciones métricas. Deben ajustarse sólo en esta autoridad tras evidencia visual.
