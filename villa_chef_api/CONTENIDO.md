# Publicar escenarios y novedades (guía para el dueño)

Desde el panel web puedes cambiar cosas del juego sin sacar otra versión.

| Se cambia desde el panel | Necesita una versión nueva del juego |
|---|---|
| Escenarios de pelea, novedades, ciudad abierta o cerrada, multijugador y mensaje de mantenimiento | Mecánicas, mapas y personajes nuevos |

El juego tiene que saber leer este contenido: una versión anterior a esa función no mostrará nada nuevo.

## Entrar
1. Abre la dirección de tu servidor terminada en `/panel/`.
2. Escribe tu usuario y contraseña de administrador.
3. Arriba, toca **CONTENIDO**.

## Poner un escenario nuevo
1. Prepara el dibujo de día: PNG o JPG de **1600x760 exactos**, hasta 4 MB. El de noche es opcional y mide lo mismo.
2. Toca **Nuevo escenario**.
3. Código: un nombre corto como `feria-de-noche` (minúsculas, números y guion). Después no se puede cambiar.
4. Nombre: lo que verá el jugador. Orden: los números menores salen primero.
5. Elige las imágenes y toca **Guardar**. Queda como **borrador**: nadie lo ve todavía.
6. Revisa la vista previa. Si está bien, toca **PUBLICAR** y luego **Sí, publicar**.

## Poner una novedad
1. Toca **Nueva novedad**.
2. Escribe código, título y texto. La imagen es opcional (hasta 1024x1024 y 2 MB).
3. Elige desde cuándo se muestra y, si quieres, hasta cuándo (hora de Chile). **Fijada** la deja arriba.
4. **Guardar**, revisar y **PUBLICAR**.

## Sacar algo o volver a ponerlo
- Entra al escenario o la novedad y toca **RETIRAR**. No se borra.
- Para que regrese, toca **VOLVER A PUBLICAR**.
- Si editas algo que ya está publicado, el panel te pide marcar una casilla: el cambio se ve de inmediato.

## Interruptores
1. Toca **Cambiar interruptores**.
2. Enciende o apaga la ciudad y el multijugador, o escribe un mensaje de mantenimiento (vacío = sin mensaje).
3. Marca la casilla de confirmación y toca **Aplicar**.

## Versiones del juego (casi siempre vacío)
En "desde" y "hasta la versión" puedes limitar algo a ciertas versiones, por ejemplo desde `1.2.0`. Vacío significa todas.

## Si algo falla
- **"La imagen debe medir exactamente 1600x760"**: cambia el tamaño en tu programa de dibujo y súbela otra vez.
- **Publicaste y no aparece**: espera un minuto, revisa las fechas y las versiones, y vuelve a abrir el juego.
- **Quién cambió qué**: botón **Ver historial**.

## Para quien instale el servidor
- Después de actualizar, una vez: `python manage.py migrate`.
- `MEDIA_ROOT` es la carpeta de las imágenes (por defecto `villa_chef_api/media`). Guárdala en un disco que no se borre (en Docker, un volumen en `/app/media`) e inclúyela en los respaldos.
- `MEDIA_URL` es la dirección pública (por defecto `/media/`).
- Con `DEBUG=False`, Django no entrega las imágenes: el servidor web debe publicar `MEDIA_ROOT` en `MEDIA_URL`, y conviene que limite las subidas a unos 10 MB.
