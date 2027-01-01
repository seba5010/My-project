# Contenido remoto en el juego (tarea 290)

Compila con `Reports/Dispatch/precompila.py` (0 errores en las cuatro pasadas). No se abrió Unity: las pruebas nuevas no se ejecutaron y nada se probó jugando ni contra el servidor.

## Archivos (rutas dentro de Assets/_Projet/Scripts)

Nuevos:
- `Network/Contenido/ContenidoLogica.cs` (363 líneas): datos del manifiesto, validaciones, límite de 60 MB, claves de escenario, versiones.
- `Network/Contenido/ContenidoRemoto.cs` (363): descarga, caché en `persistentDataPath/Contenido`, `VsActivo`, `CiudadActiva`, `MensajeVsCerrado`, `MensajeCiudadCerrada`.
- `UI/PhoneUIController.Novedades.cs` (77).
- `Core/Editor/ContenidoRemotoEditModeTests.cs` (182).

Editados:
- `Network/Modes/EscenarioPelea.cs`, líneas 25 a 40: `ElegirIndice(semilla, extras)`; `Elegir` da lo mismo que antes.
- `Network/Protocol/NetworkPacket.cs`, 70 y 114: campo `escenarios` en el saludo y en el inicio del VS.
- `Network/MultiplayerManager.cs`, 410, 456, 536 a 538 y 563 a 571: paso mínimo para llevar ese campo.
- `UI/Multiplayer/Junta3UI.cs` (113, 200 a 238, 918 a 940, 1349 y `OnDestroy`), `Junta3UI.Efectos.cs` (28 a 121), `Junta3UI.Combate.cs` (92, 315, 564), `Junta3UI.Empate.cs` (49).
- `UI/PhoneUIController.cs`, 51, 408, 1365, 1380, 1430 y 3633.

## Ajustes posteriores

También cambiaron `UI/AvisoSocialUI.cs` y las dos líneas del contador en `UI/PhoneUIController.cs`; los números de línea de ese archivo pueden haberse corrido unas pocas. Hay tres pruebas nuevas (plazo, contador y aviso), sin ejecutar.

## Escenario entre dos personas

1. Cada equipo manda en el saludo sus escenarios completos, como `codigo:hashDia[:hashNoche]` (máximo 30).
2. El anfitrión calcula los que tienen los dos, en su propio orden, y manda esa lista junto con la semilla en el paquete de inicio. El invitado no necesita un segundo mensaje de respuesta: su lista del saludo ya es la respuesta.
3. Los dos calculan el índice con la semilla sobre 7 + compartidos. De 0 a 6 son los de siempre; desde 7, los de la lista.
4. Si el otro tiene una versión vieja, el campo llega vacío o se ignora y los dos usan los 7.

Si un equipo no puede leer el dibujo elegido, ese equipo ve la cocina.

## Decisiones y dudas

- El manifiesto se vuelve a pedir al llegar al menú o al restaurante si pasaron 30 minutos (antes 6 horas); con ETag casi siempre es un 304. Las imágenes guardadas no se bajan otra vez. El plazo se guarda solo cuando todo quedó al día.
- `vs_activo` y `ciudad_activa` falta conectarlos en `ChefVsChefController` y `CityAccessConfig`. Un `false` guardado se mantiene aunque después no haya internet.
- `mantenimiento` sale en la tarjeta de avisos de amigos (`AvisoSocialUI`): arriba, 12 segundos, se cierra al tocarla, una vez por texto y por sesión. No sale con `-qaDir`, en el tutorial ni en una pelea; espera a que se pueda. El ajuste de silenciar avisos de amigos no la tapa.
- Las novedades sin leer se suman al contador de la pestaña del teléfono y al del icono Mensajes. El aviso de versión nueva sale solo dentro de Mensajes.
- El escenario descargado no lleva brasas ni cielo animado; `publico` apaga a la gente que mira.
- Las imágenes se revisan por cabecera, tamaño y sha256. No se decodifican al descargar.
