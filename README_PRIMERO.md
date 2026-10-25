# Tuliluffy — Assets completos y adaptador de acciones V3

El ZIP contiene los 7 Tuliluffy del primer pack, 16 fotogramas idle por maceta, 13 animaciones extra por variante (1.176 PNG de fotogramas de juego), vistas previas, los dos instaladores originales, y **nuevo puente V3** de integración con eventos reales de Villa del Chef, instalador `05`, verificador `06`, tests EditMode, plan y prompt para Antigravity.

## Uso rápido
1. Lee `Documentacion/PLAN_REAL_INTEGRACION.md`.
2. Copia únicamente el árbol `Assets/_Projet` en tu proyecto Unity, revisando si hay nombres coincidentes.
3. En Unity ejecuta `Villa del Chef → Tuliluffy → 01`, después `03`, después `05`.
4. Ejecuta `04` y `06` para validar. Si quieres verificar 02, hazlo justo después del paso 01 y **antes** del 03.
5. Prueba PlayMode y Android; no se ha ejecutado Unity en esta sesión.

## Reglas
- No sustituye `TouchInputManager`, `WorldClockManager`, `BuildManager`, `SaveData`, música ni sistemas del proyecto.
- No modifica escenas o partidas guardadas automáticamente.
- Riego y viento sólo exponen métodos opcionales hasta contar con fuentes reales de eventos.
- Los originales y previews incluidos son material de referencia. No importar imágenes de catálogos con fondo como sprites de juego.
- No crear commits ni hacer push de forma automática.
