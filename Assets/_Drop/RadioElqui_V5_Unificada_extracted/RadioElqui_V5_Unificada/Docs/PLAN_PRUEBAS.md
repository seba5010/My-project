# Matriz de pruebas — Radio Elqui V5

| ID | Caso | Resultado esperado | Tipo |
|---|---|---|---|
| V5-01 | Buscar término con resultados de Audius | Muestra canciones Audius y estado fuente | PlayMode / red |
| V5-02 | Buscar contenido real ccMixter con CC BY | Solo pistas con archivo MP3/OGG/WAV HTTPS y crédito | PlayMode / red |
| V5-03 | Buscar audio CC0/CC BY en Openverse | Filtra por licencia, tipo y HTTPS | PlayMode / red |
| V5-04 | Misma canción exacta en dos o tres fuentes | Un resultado, sin repeticiones | NUnit EditMode |
| V5-05 | Canción distinta con título coincidente y otro artista | No se elimina erróneamente | NUnit EditMode |
| V5-06 | Título o artista sin relación con búsqueda | No se presenta como coincidencia | NUnit EditMode |
| V5-07 | Pista con licencia BY-NC o BY-ND | No se ofrece como reproducción de fuente libre | NUnit EditMode |
| V5-08 | API devuelve HTTP 429 | Se oculta la fuente y las demás responden | PlayMode mock |
| V5-09 | API falla por timeout/500 | Circuit breaker y reintento gradual | PlayMode mock |
| V5-10 | Canción descargada retorna 404 | La pista desaparece de resultados por 5 min, no se borra del playlist | PlayMode mock |
| V5-11 | Recuperación del proveedor al vencer pausa | Reconsulta al abrir Radio Elqui o pulsar Actualizar | PlayMode mock |
| V5-12 | Buscar seguido de buscar otro término | Se cancelan solicitudes anteriores; no hay resultados antiguos | PlayMode mock |
| V5-13 | Entrar a Archivos locales durante búsqueda | No aparecen resultados online por solicitud tardía | PlayMode mock |
| V5-14 | Una pista falla en bucle | No queda repitiéndose indefinidamente | PlayMode mock |
| V5-15 | Cola con pista activa bloqueada + pista válida | Salta a la próxima pista | PlayMode |
| V5-16 | Playlist con pista que dejó de estar disponible | Conserva canción en guardado; omite reproducción temporal | EditMode/PlayMode |
| V5-17 | Mostrar licencia y créditos en UI | Texto, enlaces HTTPS, sin botones comprimidos | Android visual |
| V5-18 | Barra de progreso V4 con 3 proveedores | Avance/retroceso donde se soporte y duración correcta | Android real |
| V5-19 | Audio ambiental + música online | No se mezclan 2 audios, SFX siguen funcionando | PlayMode |
| V5-20 | Consultas reales sin acceso de red | No se queda cargando; mensajes claros | PlayMode |
| V5-21 | Reiniciar juego y restaurar JSON | Campos nuevos opcionales, listas V2 anteriores aún válidas | PlayMode |
| V5-22 | Audius no responde pero Openverse sí | Sigue mostrando Openverse | Red / mock |

**No declarar ninguna prueba PlayMode, conectividad ni Android como aprobada sin ejecutarla.**
