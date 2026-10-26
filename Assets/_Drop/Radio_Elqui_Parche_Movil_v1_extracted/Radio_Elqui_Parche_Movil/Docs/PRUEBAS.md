# Checklist de QA móvil — Radio Elqui

Marcar con PASÓ / FALLÓ / NO EJECUTADO, adjuntar captura y log si falla.

| Prueba | Criterio de aceptación |
|---|---|
| Unity compila | Cero errores de C# nuevos |
| Resolución 320×640 | Buscar y pestañas legibles sin superponer; teléfono desplazable |
| Resolución 360×800 | Texto de los resultados y acciones legibles, sin recortes |
| Resolución 1080×1920 | UI conserva proporciones y safe area |
| Campo de búsqueda | Se puede tocar, escribir y abrir teclado Android |
| Botón buscar | Fondo claramente oscuro y texto blanco; responde al toque |
| Buscar «rock» | API responde, resultados relevantes de título/género; no aparecen pistas ajenas |
| Buscar «Kidd Voodoo» | Si el artista no está en Audius, estado claro sin resultados inventados |
| Buscar «kid vodoo» | Una pista irrelevante no se presenta como coincidencia; sugerir revisar ortografía |
| Sin internet | Error legible, sin spinner infinito ni bloqueo de la UI |
| Error HTTP 429 | Mensaje legible y posibilidad de reintentar |
| Reproducir pista autorizada | Audio audible (no solo «Reproduciendo» en UI) |
| Pasar a siguiente | Detiene pista anterior y suena la siguiente |
| Cola y playlists | Botones grandes, acciones no pisan el título |
| Historial | Se añade solo al comenzar una canción real |
| Juego pausado | Búsqueda responde o informa claramente del bloqueo; controles no congelados |
| Teléfono cerrado | Si radio está sonando, continúa según regla de juego |
| Android | Captura física y revisión del teclado/Safe Area; no basta el simulador |

**No considerar la búsqueda como prueba de streaming.** Son dos subsistemas separados.

### Si continúa ilegible

1. En Unity: inspeccionar `PhoneCanvas_Root` y `PhoneUIController.ApplySafeArea()`.
2. Tomar capturas a escala original de la build y del Editor.
3. Revisar la escala combinada de CanvasScaler (1920×1080), `panel.localScale` y las fuentes; no aumentar todas las fuentes globales, porque dañaría otras apps del teléfono.
4. Asegurar un mínimo físico de tipografía legible y controles cómodos al tacto; si el contenedor ocupa menos del ancho esperado, ajustar la estructura completa del teléfono de forma localizada y validar todas las demás apps.
